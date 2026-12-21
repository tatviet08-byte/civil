using System;
using System.IO;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.Colors;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.GraphicsInterface;
using Autodesk.AutoCAD.Runtime;
using RoadTcvn.Core.Standards;

namespace RoadTcvn.Civil.Commands;

public sealed class SetupCommands
{
    /// <summary>
    /// Tạo layer và kiểu chữ theo cấu hình thiết lập bản vẽ. Đối tượng đã có thì cập nhật thuộc tính,
    /// không xoá gì. Có thể chạy lại nhiều lần.
    /// </summary>
    [CommandMethod("TCVN_THIETLAP")]
    public void SetupDrawing()
    {
        var doc = Application.DocumentManager.MdiActiveDocument;
        var ed = doc.Editor;
        var db = doc.Database;

        var pluginDir = Path.GetDirectoryName(typeof(SetupCommands).Assembly.Location);
        var setup = DrawingSetup.Load(pluginDir);
        var errors = setup.Validate();
        if (errors.Count > 0)
        {
            foreach (var e in errors) ed.WriteMessage($"\n[LỖI cấu hình] {e}");
            return;
        }

        int layersNew = 0, layersUpd = 0, stylesNew = 0, stylesUpd = 0;
        using (doc.LockDocument())
        using (var tr = db.TransactionManager.StartTransaction())
        {
            var ltTable = (LinetypeTable)tr.GetObject(db.LinetypeTableId, OpenMode.ForRead);
            var layers = (LayerTable)tr.GetObject(db.LayerTableId, OpenMode.ForRead);

            foreach (var def in setup.Layers)
            {
                var ltId = EnsureLinetype(db, tr, ltTable, def.Linetype, ed);

                LayerTableRecord ltr;
                if (layers.Has(def.Name))
                {
                    ltr = (LayerTableRecord)tr.GetObject(layers[def.Name], OpenMode.ForWrite);
                    layersUpd++;
                }
                else
                {
                    ltr = new LayerTableRecord { Name = def.Name };
                    if (!layers.IsWriteEnabled) layers.UpgradeOpen();
                    layers.Add(ltr);
                    tr.AddNewlyCreatedDBObject(ltr, true);
                    layersNew++;
                }

                ltr.Color = Color.FromColorIndex(ColorMethod.ByAci, def.Color);
                if (!ltId.IsNull) ltr.LinetypeObjectId = ltId;
                ltr.LineWeight = (LineWeight)def.Lineweight;
                ltr.IsPlottable = def.Plot;
                if (!string.IsNullOrEmpty(def.Description)) ltr.Description = def.Description;
            }

            var styles = (TextStyleTable)tr.GetObject(db.TextStyleTableId, OpenMode.ForRead);
            foreach (var def in setup.TextStyles)
            {
                TextStyleTableRecord ts;
                if (styles.Has(def.Name))
                {
                    ts = (TextStyleTableRecord)tr.GetObject(styles[def.Name], OpenMode.ForWrite);
                    stylesUpd++;
                }
                else
                {
                    ts = new TextStyleTableRecord { Name = def.Name };
                    if (!styles.IsWriteEnabled) styles.UpgradeOpen();
                    styles.Add(ts);
                    tr.AddNewlyCreatedDBObject(ts, true);
                    stylesNew++;
                }

                // Font TrueType (Arial...) hiển thị đúng tiếng Việt Unicode.
                ts.Font = new FontDescriptor(def.Font, def.Bold, false, 0, 0);
                ts.XScale = def.WidthFactor;
                ts.ObliquingAngle = def.Oblique * Math.PI / 180.0;
                ts.TextSize = 0; // chiều cao do nhãn/kiểu Civil 3D quyết định
            }

            tr.Commit();
        }

        ed.WriteMessage($"\nThiết lập xong: layer mới {layersNew}, cập nhật {layersUpd}; kiểu chữ mới {stylesNew}, cập nhật {stylesUpd}.");
    }

    private static ObjectId EnsureLinetype(Database db, Transaction tr, LinetypeTable table, string name, Autodesk.AutoCAD.EditorInput.Editor ed)
    {
        if (table.Has(name)) return table[name];
        try
        {
            db.LoadLineTypeFile(name, "acadiso.lin");
        }
        catch (Autodesk.AutoCAD.Runtime.Exception)
        {
            ed.WriteMessage($"\nKhông nạp được kiểu nét '{name}' từ acadiso.lin, giữ nét mặc định.");
            return ObjectId.Null;
        }
        var refreshed = (LinetypeTable)tr.GetObject(db.LinetypeTableId, OpenMode.ForRead);
        return refreshed.Has(name) ? refreshed[name] : ObjectId.Null;
    }
}
