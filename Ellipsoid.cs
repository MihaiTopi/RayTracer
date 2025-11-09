using System;


namespace rt
{
    public class Ellipsoid : Geometry
    {
        private Vector Center { get; }
        private Vector SemiAxesLength { get; }
        private double Radius { get; }
        
        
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

        public override Intersection GetIntersection(Line line, double minDist, double maxDist)
        {
            // DONE
            
            Vector oc = line.X0 - Center;
            double A = (line.Dx.X * line.Dx.X) / (SemiAxesLength.X * SemiAxesLength.X)
                       + (line.Dx.Y * line.Dx.Y) / (SemiAxesLength.Y * SemiAxesLength.Y)
                       + (line.Dx.Z * line.Dx.Z) / (SemiAxesLength.Z * SemiAxesLength.Z);


            double B = 2 * ((oc.X * line.Dx.X) / (SemiAxesLength.X * SemiAxesLength.X)
                            + (oc.Y * line.Dx.Y) / (SemiAxesLength.Y * SemiAxesLength.Y)
                            + (oc.Z * line.Dx.Z) / (SemiAxesLength.Z * SemiAxesLength.Z));

            double C = (oc.X * oc.X) / (SemiAxesLength.X * SemiAxesLength.X)
                + (oc.Y * oc.Y) / (SemiAxesLength.Y * SemiAxesLength.Y)
                + (oc.Z * oc.Z) / (SemiAxesLength.Z * SemiAxesLength.Z) - 1;

            double discriminant = B*B - 4*A*C;

            if(discriminant < 0)
                return Intersection.NONE;

            double sqrtDisc = Math.Sqrt(discriminant);
            double t1 = (-B - sqrtDisc) / (2*A);
            double t2 = (-B + sqrtDisc) / (2*A);

            double t = double.MaxValue;
            if(t1 >= minDist && t1 <= maxDist) t = t1;
            else if(t2 >= minDist && t2 <= maxDist) t = t2;

            if(t == double.MaxValue) return Intersection.NONE;

            Vector position = line.CoordinateToPosition(t);

            Vector normal = new Vector(
                (position.X - Center.X) / (SemiAxesLength.X * SemiAxesLength.X),
                (position.Y - Center.Y) / (SemiAxesLength.Y * SemiAxesLength.Y),
                (position.Z - Center.Z) / (SemiAxesLength.Z * SemiAxesLength.Z)
            ).Normalize();

            return new Intersection(true, true, this, line, t, normal, Material, Color);
            //return Intersection.NONE;
        }
    }
}
