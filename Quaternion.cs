using System;

namespace rt;

public class Quaternion(double w, double x, double y, double z)
{
    public static readonly Quaternion NONE = new(0, 1, 0, 0);
    public double W { get; set; } = w;
    public double X { get; set; } = x;
    public double Y { get; set; } = y;
    public double Z { get; set; } = z;

    public Quaternion Normalize()
    {
        var a = Math.Sqrt(W*W+X*X+Y*Y+Z*Z);
        W /= a;
        X /= a;
        Y /= a;
        Z /= a;
        return this;
    }
    
    public static Quaternion FromAxisAngle(double aa, Vector axis)
    {
        // TODO: ADD CODE HERE
        axis = new Vector(axis).Normalize();

        double half = aa / 2.0; // is the angle
        double s = Math.Sin(half);

        return new Quaternion(
            Math.Cos(half),
            axis.X * s,
            axis.Y * s,
            axis.Z * s
        ).Normalize();
        //return NONE;
    }
    
    public Quaternion Conjugate()
    {
        return new Quaternion(W, -X, -Y, -Z);
    }

    public static Quaternion operator *(Quaternion a, Quaternion b)
    {
        return new Quaternion(
            a.W*b.W - a.X*b.X - a.Y*b.Y - a.Z*b.Z,
            a.W*b.X + a.X*b.W + a.Y*b.Z - a.Z*b.Y,
            a.W*b.Y - a.X*b.Z + a.Y*b.W + a.Z*b.X,
            a.W*b.Z + a.X*b.Y - a.Y*b.X + a.Z*b.W
        );
    }
}