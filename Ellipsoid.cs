using System;
using System.Numerics;


namespace rt
{
    public class Ellipsoid : Geometry
    {
        private Vector Center { get; }
        private Vector SemiAxesLength { get; }
        private double Radius { get; }
        public Quaternion Rotation { get; set;  } = Quaternion.NONE;
        
        
        public Ellipsoid(Vector center, Vector semiAxesLength, double radius, Material material, Color color) : base(material, color)
        {
            Center = center;
            SemiAxesLength = semiAxesLength;
            Radius = radius;
        }

        public Ellipsoid(Vector center, Vector semiAxesLength, double radius, Color color) : base(color)
        {
            Center = center;
            SemiAxesLength = semiAxesLength;
            Radius = radius;
        }
        
        public Ellipsoid (Ellipsoid e) : this(new Vector(e.Center), new Vector(e.SemiAxesLength), e.Radius, new Material(e.Material), new Color(e.Color))
        {
        }

        public override Intersection GetIntersection(Line line, double minDist, double maxDist)
        {
            // DONE
            bool rotated = !(Rotation.W == 1 && Rotation.X == 0 && Rotation.Y == 0 && Rotation.Z == 0);
    
            Line localLine = line;

            if (rotated)
            {
                // I move ray into ellipsoid local space first
                Vector localOrigin = line.X0 - Center;
                Vector localDir = new Vector(line.Dx);

                // apply the inverse rotation (rotate ray into object space)
                Quaternion inv = Rotation.Conjugate();

                localOrigin.Rotate(inv);
                localDir.Rotate(inv);

                localLine = new Line(localOrigin, localOrigin + localDir);
            }
            else
            {
                localLine = new Line(line.X0 - Center, line.X0 - Center + line.Dx); // if no rotation
            }

            Vector oc = localLine.X0;
            Vector d = localLine.Dx;

            double A = (d.X * d.X) / (SemiAxesLength.X * SemiAxesLength.X)
                     + (d.Y * d.Y) / (SemiAxesLength.Y * SemiAxesLength.Y)
                     + (d.Z * d.Z) / (SemiAxesLength.Z * SemiAxesLength.Z);

            double B = 2 * ((oc.X * d.X) / (SemiAxesLength.X * SemiAxesLength.X)
                          + (oc.Y * d.Y) / (SemiAxesLength.Y * SemiAxesLength.Y)
                          + (oc.Z * d.Z) / (SemiAxesLength.Z * SemiAxesLength.Z));

            double C = (oc.X * oc.X) / (SemiAxesLength.X * SemiAxesLength.X)
                     + (oc.Y * oc.Y) / (SemiAxesLength.Y * SemiAxesLength.Y)
                     + (oc.Z * oc.Z) / (SemiAxesLength.Z * SemiAxesLength.Z)
                     - 1.0;

            double discriminant = B * B - 4 * A * C;

            if (discriminant < 0) return Intersection.NONE;

            double sqrtDisc = Math.Sqrt(discriminant);
            double t1 = (-B - sqrtDisc) / (2 * A);
            double t2 = (-B + sqrtDisc) / (2 * A);

            double t = double.MaxValue;
            if (t1 >= minDist && t1 <= maxDist) t = t1;
            else if (t2 >= minDist && t2 <= maxDist) t = t2;

            if (t == double.MaxValue) return Intersection.NONE;

            // compute hit position
            Vector localPos = localLine.CoordinateToPosition(t);

            // compute normal
            Vector localNormal = new Vector(
                localPos.X / (SemiAxesLength.X * SemiAxesLength.X),
                localPos.Y / (SemiAxesLength.Y * SemiAxesLength.Y),
                localPos.Z / (SemiAxesLength.Z * SemiAxesLength.Z)
            ).Normalize();

            Vector worldPos = localPos;
            Vector worldNormal = localNormal;

            if (rotated)
            {
                // rotation back to world space
                worldPos.Rotate(Rotation);
                worldNormal.Rotate(Rotation);
                worldNormal.Normalize();
            }

            // move back the world
            worldPos += Center;

            return new Intersection(true, true, this, line, t, worldNormal, Material, Color);
            //return Intersection.NONE;
        }
    }
}
