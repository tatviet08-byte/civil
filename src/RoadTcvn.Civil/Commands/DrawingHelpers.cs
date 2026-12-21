using System.Collections.Generic;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;

namespace RoadTcvn.Civil.Commands;

/// <summary>Vẽ đối tượng AutoCAD cơ bản (đường, chữ, khung) vào Model space.</summary>
internal sealed class DrawingHelpers
{
    private readonly Database _db;
    private readonly Transaction _tr;
    private readonly BlockTableRecord _space;

    public DrawingHelpers(Database db, Transaction tr, ObjectId? spaceId = null)
    {
        _db = db;
        _tr = tr;
        var bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
        _space = (BlockTableRecord)tr.GetObject(spaceId ?? bt[BlockTableRecord.ModelSpace], OpenMode.ForWrite);
    }

    public ObjectId Add(Entity e, string? layer = null)
    {
        if (layer != null && LayerExists(layer)) e.Layer = layer;
        var id = _space.AppendEntity(e);
        _tr.AddNewlyCreatedDBObject(e, true);
        return id;
    }

    public ObjectId Rect(double x, double y, double w, double h, string? layer = null, double width = 0)
    {
        var pl = new Polyline();
        pl.AddVertexAt(0, new Point2d(x, y), 0, width, width);
        pl.AddVertexAt(1, new Point2d(x + w, y), 0, width, width);
        pl.AddVertexAt(2, new Point2d(x + w, y + h), 0, width, width);
        pl.AddVertexAt(3, new Point2d(x, y + h), 0, width, width);
        pl.Closed = true;
        return Add(pl, layer);
    }

    public ObjectId Line(Point3d a, Point3d b, string? layer = null) => Add(new Line(a, b), layer);

    public ObjectId Text(string s, Point3d at, double height, string? layer = null,
        TextHorizontalMode h = TextHorizontalMode.TextLeft, TextVerticalMode v = TextVerticalMode.TextBase, double rotation = 0)
    {
        var t = new DBText
        {
            TextString = s,
            Height = height,
            Position = at,
            Rotation = rotation,
            TextStyleId = TextStyle("TCVN_CHU"),
        };
        if (h != TextHorizontalMode.TextLeft || v != TextVerticalMode.TextBase)
        {
            t.HorizontalMode = h;
            t.VerticalMode = v;
            t.AlignmentPoint = at;
        }
        return Add(t, layer);
    }

    public ObjectId Arc(Point3d center, double radius, double startAngle, double endAngle, string? layer = null) =>
        Add(new Arc(center, radius, startAngle, endAngle), layer);

    public ObjectId Polyline(IReadOnlyList<Point2d> pts, string? layer = null, bool closed = false)
    {
        var pl = new Polyline();
        for (var i = 0; i < pts.Count; i++) pl.AddVertexAt(i, pts[i], 0, 0, 0);
        pl.Closed = closed;
        return Add(pl, layer);
    }

    public bool LayerExists(string name)
    {
        var lt = (LayerTable)_tr.GetObject(_db.LayerTableId, OpenMode.ForRead);
        return lt.Has(name);
    }

    public ObjectId TextStyle(string name)
    {
        var ts = (TextStyleTable)_tr.GetObject(_db.TextStyleTableId, OpenMode.ForRead);
        return ts.Has(name) ? ts[name] : _db.Textstyle;
    }

    /// <summary>Số đơn vị bản vẽ trên 1 m theo INSUNITS (mặc định coi là m).</summary>
    public static double UnitsPerMeter(Database db) => db.Insunits switch
    {
        UnitsValue.Millimeters => 1000,
        UnitsValue.Centimeters => 100,
        UnitsValue.Decimeters => 10,
        _ => 1,
    };

    /// <summary>
    /// Khung tên đơn giản: ô lớn ghi tên bản vẽ, các ô tỉ lệ, số tờ, ghi chú.
    /// k = số đơn vị bản vẽ trên 1 mm giấy. (x, y) là góc dưới phải khung tên.
    /// </summary>
    public void TitleBlock(double xRight, double yBottom, double k, double widthMm, double heightMm,
        string title, string subtitle, string scaleText, string sheetText, string layer = "KHUNG_TEN")
    {
        double w = widthMm * k, h = heightMm * k;
        double x0 = xRight - w, y0 = yBottom;
        Rect(x0, y0, w, h, layer);
        // chia 3 hàng: tên bản vẽ (1/2), tiêu đề phụ (1/4), tỉ lệ + số tờ (1/4)
        var r1 = y0 + h * 0.25;
        var r2 = y0 + h * 0.5;
        Line(new Point3d(x0, r1, 0), new Point3d(xRight, r1, 0), layer);
        Line(new Point3d(x0, r2, 0), new Point3d(xRight, r2, 0), layer);
        var mid = x0 + w * 0.5;
        Line(new Point3d(mid, y0, 0), new Point3d(mid, r1, 0), layer);

        var cx = x0 + w / 2;
        Text(title, new Point3d(cx, r2 + h * 0.25, 0), 5 * k, "GHICHU_CHU", TextHorizontalMode.TextCenter, TextVerticalMode.TextVerticalMid);
        Text(subtitle, new Point3d(cx, r1 + h * 0.125, 0), 3 * k, "GHICHU_CHU", TextHorizontalMode.TextCenter, TextVerticalMode.TextVerticalMid);
        Text(scaleText, new Point3d(x0 + w * 0.25, y0 + h * 0.125, 0), 3 * k, "GHICHU_CHU", TextHorizontalMode.TextCenter, TextVerticalMode.TextVerticalMid);
        Text(sheetText, new Point3d(x0 + w * 0.75, y0 + h * 0.125, 0), 3 * k, "GHICHU_CHU", TextHorizontalMode.TextCenter, TextVerticalMode.TextVerticalMid);
    }
}
