using System;

namespace rt
{
    class RayTracer(Geometry[] geometries, Light[] lights)
    {
        private double ImageToViewPlane(int n, int imgSize, double viewPlaneSize)
        {
            return -n * viewPlaneSize / imgSize + viewPlaneSize / 2;
        }

        private Intersection FindFirstIntersection(Line ray, double minDist, double maxDist)
        {
            var intersection = Intersection.NONE;

            foreach (var geometry in geometries)
            {
                var intr = geometry.GetIntersection(ray, minDist, maxDist);

                if (!intr.Valid || !intr.Visible) continue;

                if (!intersection.Valid || !intersection.Visible)
                {
                    intersection = intr;
                }
                else if (intr.T < intersection.T)
                {
                    intersection = intr;
                }
            }

            return intersection;
        }

        private bool IsLit(Vector point, Light light)
        {
            // TODO
            Vector toLight = light.Position - point;
            double distanceToLight = toLight.Length();
            toLight.Normalize();

            // Explicit ray definition: origin and DIRECTION (not origin + direction)
            // Line shadowRay = new Line(point + toLight * 0.001, point + toLight * 0.002);
            Line shadowRay = new Line(point + toLight * 0.001, point + toLight * distanceToLight);

            // Check if anything blocks light before reaching the light
            Intersection occ = FindFirstIntersection(shadowRay, 0.001, distanceToLight);

            return !occ.Valid;
            //return true;
        }

        public void Render(Camera camera, int width, int height, string filename)
        {
            var background = new Color(0.2, 0.2, 0.2, 1.0);

            var image = new Image(width, height);

            double aspectRatio = (double)width / height;
            double viewPlaneWidth = camera.ViewPlaneWidth;
            double viewPlaneHeight = viewPlaneWidth / aspectRatio;
            
            for (var i = 0; i < width; i++)
            {
                for (var j = 0; j < height; j++)
                {
                    // DONE
                    
                    double x = ImageToViewPlane(i, width, viewPlaneWidth);
                    double y = ImageToViewPlane(j, height, viewPlaneHeight);

                    Vector right = camera.Direction ^ camera.Up; // cross product in order to have the right vector
                    right.Normalize();
                    
                    Vector pixelPos = camera.Position + camera.Direction * camera.ViewPlaneDistance
                                                      + right * x + camera.Up * y;

                    Line ray = new Line(camera.Position, pixelPos);

                    Intersection hit = FindFirstIntersection(ray, 0.001, double.MaxValue);

                    Color pixelColor = background;

                    if (hit.Valid)
                    {
                        //pixelColor = new Color(0, 0, 0, 1);
                        pixelColor = hit.Color * hit.Material.Ambient;
                        
                        foreach (var light in lights)
                        {
                            Vector L = light.Position - hit.Position;
                            L.Normalize();

                            if (IsLit(hit.Position, light))
                            {
                                double intensity = Math.Max(0, hit.Normal * L); // dot product
                                pixelColor += hit.Color * light.Diffuse * intensity;
                            }
                        }
                    }
                    image.SetPixel(i, j, pixelColor);
                }
            }

            image.Store(filename);
        }
    }
}