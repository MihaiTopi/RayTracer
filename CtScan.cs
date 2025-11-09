using System;
using System.IO;
using System.Text.RegularExpressions;

namespace rt;

public class CtScan: Geometry
{
    private readonly Vector _position;
    private readonly double _scale;
    private readonly ColorMap _colorMap;
    private readonly byte[] _data;

    private readonly int[] _resolution = new int[3];
    private readonly double[] _thickness = new double[3];
    private readonly Vector _v0;
    private readonly Vector _v1;

    public CtScan(string datFile, string rawFile, Vector position, double scale, ColorMap colorMap) : base(Color.NONE)
    {
        _position = position;
        _scale = scale;
        _colorMap = colorMap;

        var lines = File.ReadLines(datFile);
        foreach (var line in lines)
        {
            var kv = Regex.Replace(line, "[:\\t ]+", ":").Split(":");
            if (kv[0] == "Resolution")
            {
                _resolution[0] = Convert.ToInt32(kv[1]);
                _resolution[1] = Convert.ToInt32(kv[2]);
                _resolution[2] = Convert.ToInt32(kv[3]);
            } else if (kv[0] == "SliceThickness")
            {
                _thickness[0] = Convert.ToDouble(kv[1]);
                _thickness[1] = Convert.ToDouble(kv[2]);
                _thickness[2] = Convert.ToDouble(kv[3]);
            }
        }

        _v0 = position;
        _v1 = position + new Vector(_resolution[0]*_thickness[0]*scale, _resolution[1]*_thickness[1]*scale, _resolution[2]*_thickness[2]*scale);

        var len = _resolution[0] * _resolution[1] * _resolution[2];
        _data = new byte[len];
        using FileStream f = new FileStream(rawFile, FileMode.Open, FileAccess.Read);
        if (f.Read(_data, 0, len) != len)
        {
            throw new InvalidDataException($"Failed to read the {len}-byte raw data");
        }
    }
    
    private ushort Value(int x, int y, int z)
    {
        if (x < 0 || y < 0 || z < 0 || x >= _resolution[0] || y >= _resolution[1] || z >= _resolution[2])
        {
            return 0;
        }

        return _data[z * _resolution[1] * _resolution[0] + y * _resolution[0] + x];
    }
    private bool IntersectAABB(Line line, Vector min, Vector max, double minDist, double maxDist, out double tEnter, out double tExit)
    {
        tEnter = minDist;
        tExit = maxDist;

        Vector origin = line.X0;
        Vector dir = line.Dx;

        for (int axis = 0; axis < 3; axis++)
        {
            double o = axis == 0 ? origin.X : axis == 1 ? origin.Y : origin.Z;
            double d = axis == 0 ? dir.X    : axis == 1 ? dir.Y    : dir.Z;
            double mn = axis == 0 ? min.X : axis == 1 ? min.Y : min.Z;
            double mx = axis == 0 ? max.X : axis == 1 ? max.Y : max.Z;

            if (Math.Abs(d) < 1e-8)
            {
                if (o < mn || o > mx)
                    return false; // Parallel and outside bounds
            }
            else
            {
                double t1 = (mn - o) / d;
                double t2 = (mx - o) / d;

                if (t1 > t2) (t1, t2) = (t2, t1);

                if (t1 > tEnter) tEnter = t1;
                if (t2 < tExit)  tExit = t2;

                if (tEnter > tExit)
                    return false;
            }
        }
        return true;
    }

    public override Intersection GetIntersection(Line line, double minDist, double maxDist)
    {
        // Step 1: check bounding box
        if (!IntersectAABB(line, _v0, _v1, minDist, maxDist, out double tEnter, out double tExit))
            return Intersection.NONE;

        // Step 2: volume ray marching with alpha blending
        double step = Math.Min(_thickness[0], Math.Min(_thickness[1], _thickness[2])) * _scale;

        Color accumColor = new Color(0, 0, 0, 0);
        Vector lastPos = null;

        for (double t = tEnter; t <= tExit; t += step)
        {
            Vector p = line.X0 + line.Dx * t;
            Color voxelColor = GetColor(p);

            // skip fully transparent voxels
            if (voxelColor.Alpha < 0.01)
                continue;

            // Alpha compositing: front-to-back
            double alpha = voxelColor.Alpha * (1 - accumColor.Alpha);
            accumColor += voxelColor * alpha;

            lastPos = p;

            // early exit if fully opaque
            if (accumColor.Alpha >= 0.95)
                break;
        }

        if (accumColor.Alpha < 0.01)
            return Intersection.NONE;

        // Step 3: compute normal at last visible voxel for lighting
        Vector normal = GetNormal(lastPos);

        return new Intersection(
            true,                  // Valid
            true,                  // Visible
            this,                  // Geometry
            line,                  // Line
            (lastPos - line.X0).Length(), // T distance along ray
            normal,
            Material.FromColor(accumColor), // temporary material from voxel color
            accumColor
        );
    }

    
    private int[] GetIndexes(Vector v)
    {
        return new []{
            (int)Math.Floor((v.X - _position.X) / _thickness[0] / _scale), 
            (int)Math.Floor((v.Y - _position.Y) / _thickness[1] / _scale),
            (int)Math.Floor((v.Z - _position.Z) / _thickness[2] / _scale)};
    }
    private Color GetColor(Vector v)
    {
        int[] idx = GetIndexes(v);

        ushort value = Value(idx[0], idx[1], idx[2]);
        return _colorMap.GetColor(value);
    }

    private Vector GetNormal(Vector v)
    {
        int[] idx = GetIndexes(v);
        double x0 = Value(idx[0] - 1, idx[1], idx[2]);
        double x1 = Value(idx[0] + 1, idx[1], idx[2]);
        double y0 = Value(idx[0], idx[1] - 1, idx[2]);
        double y1 = Value(idx[0], idx[1] + 1, idx[2]);
        double z0 = Value(idx[0], idx[1], idx[2] - 1);
        double z1 = Value(idx[0], idx[1], idx[2] + 1);

        return new Vector(x1 - x0, y1 - y0, z1 - z0).Normalize();
    }
}