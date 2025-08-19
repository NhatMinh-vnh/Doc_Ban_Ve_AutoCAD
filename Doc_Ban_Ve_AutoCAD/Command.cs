// Commands.cs (phiên bản báo cáo có cấu trúc)
using System;
using System.Collections.Generic;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Runtime;

[assembly: CommandClass(typeof(MyAutoCADAnalyzer.Commands))]
namespace MyAutoCADAnalyzer
{
    public class Commands
    {
        [CommandMethod("COUNTOBJECTS")] // Tên lệnh mới
        public static void CountObjectsHierarchically()
        {
            Document acDoc = Application.DocumentManager.MdiActiveDocument;
            if (acDoc == null) return;
            Database acCurDb = acDoc.Database;
            Editor acEditor = acEditor = acDoc.Editor;

            acEditor.WriteMessage("\nBẮT ĐẦU PHÂN TÍCH BẢN VẼ THEO CẤU TRÚC...");

            using (Transaction acTrans = acCurDb.TransactionManager.StartTransaction())
            {
                try
                {
                    // 1. Tạo ra 2 dictionary riêng biệt
                    var modelspaceCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                    var blockContentCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

                    BlockTable bt = acTrans.GetObject(acCurDb.BlockTableId, OpenMode.ForRead) as BlockTable;
                    BlockTableRecord ms = acTrans.GetObject(bt[BlockTableRecord.ModelSpace], OpenMode.ForRead) as BlockTableRecord;

                    // 2. Vòng lặp chính để duyệt Model Space
                    foreach (ObjectId objId in ms)
                    {
                        if (objId.IsErased) continue;
                        Entity ent = acTrans.GetObject(objId, OpenMode.ForRead) as Entity;
                        if (ent == null) continue;

                        // 3. Logic phân loại
                        if (ent is BlockReference br)
                        {
                            // Nếu là BlockReference, đếm nó vào modelspaceCounts
                            string key = "BlockReference";
                            if (modelspaceCounts.ContainsKey(key)) modelspaceCounts[key]++;
                            else modelspaceCounts[key] = 1;

                            // Và bắt đầu đệ quy để đếm nội dung của nó vào blockContentCounts
                            BlockTableRecord blockDef = acTrans.GetObject(br.BlockTableRecord, OpenMode.ForRead) as BlockTableRecord;
                            CountEntitiesInBtr(blockDef, acTrans, blockContentCounts);
                        }
                        else
                        {
                            // Nếu là entity thường, đếm nó vào modelspaceCounts
                            string key = ent.GetType().Name;
                            if (modelspaceCounts.ContainsKey(key)) modelspaceCounts[key]++;
                            else modelspaceCounts[key] = 1;
                        }
                    }

                    // 4. In báo cáo theo cấu trúc
                    acEditor.WriteMessage("\n===== BÁO CÁO CẤU TRÚC ĐỐI TƯỢNG =====");
                    foreach (var kvp in modelspaceCounts)
                    {
                        acEditor.WriteMessage($"\n- {kvp.Key}: {kvp.Value}");

                        // Nếu là mục BlockReference, in nội dung bên trong block
                        if (kvp.Key.Equals("BlockReference", StringComparison.OrdinalIgnoreCase))
                        {
                            foreach (var block_kvp in blockContentCounts)
                            {
                                acEditor.WriteMessage($"\n    + {block_kvp.Key}: {block_kvp.Value}");
                            }
                        }
                    }
                    acEditor.WriteMessage("\n===== KẾT THÚC BÁO CÁO =====");
                }
                catch (System.Exception ex)
                {
                    acEditor.WriteMessage($"\nLỖI: {ex.Message}");
                }
                acTrans.Commit();
            }
        }

        // Hàm này giờ chỉ dùng để đếm nội dung block, không cần thay đổi
        private static void CountEntitiesInBtr(BlockTableRecord btr, Transaction tr, Dictionary<string, int> counts)
        {
            if (btr == null || btr.IsErased) return;
            foreach (ObjectId objId in btr)
            {
                if (objId.IsErased) continue;
                Entity ent = tr.GetObject(objId, OpenMode.ForRead) as Entity;
                if (ent == null) continue;

                if (ent is BlockReference br)
                {
                    BlockTableRecord blockDef = tr.GetObject(br.BlockTableRecord, OpenMode.ForRead) as BlockTableRecord;
                    CountEntitiesInBtr(blockDef, tr, counts); // Đệ quy cho block lồng nhau
                }
                else
                {
                    string typeName = ent.GetType().Name;
                    if (counts.ContainsKey(typeName)) counts[typeName]++;
                    else counts[typeName] = 1;
                }
            }
        }
    }
}