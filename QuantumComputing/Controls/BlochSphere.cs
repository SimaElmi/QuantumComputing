using System;
using System.Numerics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using HelixToolkit.Wpf;

namespace QuantumComputing.Controls
{
    public class BlochSphere : ModelVisual3D
    {
        private const double SphereRadius = 1.0;

        private readonly SphereVisual3D Orangeball;
        private readonly SphereVisual3D EstimatedPoint;

        // bindings (Alpha/Beta) 
        //the static Alphaproperty field holds DP identifier and methadata and actual alpha value store by instance get and set
        public static readonly DependencyProperty AlphaProperty =

            
            DependencyProperty.Register(nameof(Alpha), typeof(Complex), typeof(BlochSphere),
                new PropertyMetadata(new Complex(1, 0), OnAnyPropertyChanged));

        public static readonly DependencyProperty BetaProperty =

            DependencyProperty.Register(nameof(Beta), typeof(Complex), typeof(BlochSphere),
                new PropertyMetadata(new Complex(0, 0), OnAnyPropertyChanged));

        public Complex Alpha
        {
            get => (Complex)GetValue(AlphaProperty);
            set => SetValue(AlphaProperty, value);
        }

        public Complex Beta
        {
            get => (Complex)GetValue(BetaProperty);
            set => SetValue(BetaProperty, value);
        }

        // Estimated bindings (EstX/EstY/EstZ) 
        public static readonly DependencyProperty EstXProperty =

            DependencyProperty.Register(nameof(EstX), typeof(double), typeof(BlochSphere),
                new PropertyMetadata(0.0, OnAnyPropertyChanged));

        public static readonly DependencyProperty EstYProperty =

            DependencyProperty.Register(nameof(EstY), typeof(double), typeof(BlochSphere),
                new PropertyMetadata(0.0, OnAnyPropertyChanged));

        public static readonly DependencyProperty EstZProperty =
            DependencyProperty.Register(nameof(EstZ), typeof(double), typeof(BlochSphere),
                new PropertyMetadata(1.0, OnAnyPropertyChanged));

        public double EstX
        {
            get => (double)GetValue(EstXProperty);
            set => SetValue(EstXProperty, value);
        }

        public double EstY
        {
            get => (double)GetValue(EstYProperty);
            set => SetValue(EstYProperty, value);
        }

        public double EstZ
        {
            get => (double)GetValue(EstZProperty);
            set => SetValue(EstZProperty, value);
        }

        //DP callback must be static
        private static void OnAnyPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            //cast d 
            var bloch = (BlochSphere)d;

            bloch.SetState(bloch.Alpha, bloch.Beta);                 // ideal point
            bloch.SetEstimated(bloch.EstX, bloch.EstY, bloch.EstZ);  // estimated point
        }

        public BlochSphere()
        {
            var sphere = new SphereVisual3D
            {
                

                Center = new Point3D(0, 0, 0),
                Radius = SphereRadius,
                Material = MaterialHelper.CreateMaterial(
                    new SolidColorBrush(Color.FromArgb(80, 180, 180, 180)))
            };
            //makes the inside surface visible too
            sphere.BackMaterial = sphere.Material;
            Children.Add(sphere);

            AddAxis(new Vector3D(1, 0, 0), Brushes.Red);
            AddAxis(new Vector3D(0, 1, 0), Brushes.Green);
            AddAxis(new Vector3D(0, 0, 1), Brushes.Blue);

            var equator = new TubeVisual3D
            {
                Path = CreateCirclePath(SphereRadius, 120),
                Diameter = 0.01,
                Fill = new SolidColorBrush(Color.FromArgb(140, 150, 150, 220))
            };
            Children.Add(equator);

            // Ideal (exact) point
            Orangeball = new SphereVisual3D
            {
                Center = new Point3D(0, 0, SphereRadius), //distance from center
                Radius = 0.085,
                Material = Materials.Orange
            };
            Children.Add(Orangeball);

            // Estimated (shots) point  (FIX: no Materials.orangeball)

            EstimatedPoint = new SphereVisual3D
            {
                Center = new Point3D(0, 0, SphereRadius),
                Radius = 0.134,
                Material = MaterialHelper.CreateMaterial(Brushes.Cyan),
                //RenderOrder = 1000
            };
            Children.Add(EstimatedPoint);

            // initial draw
            SetState(Alpha, Beta);
            SetEstimated(EstX, EstY, EstZ);
        }

        private void AddAxis(Vector3D dir, Brush color)
        {
            var axis = new ArrowVisual3D
            {
                Origin = new Point3D(0, 0, 0),
                Direction = dir,
                Diameter = 0.02,
                HeadLength = 0.08,
                Fill = color
            };
            Children.Add(axis);
        }

        // Ideal point from (alpha, beta)
        private void SetState(Complex alpha, Complex beta)
        {
            var (x, y, z) = BlochFromState(alpha, beta);
            SetPoint(Orangeball, x, y, z);
        }

        // Estimated point directly from XYZ
        private void SetEstimated(double x, double y, double z)
        {
            /*  double norm = Math.Sqrt(x * x + y * y + z * z);
              if (norm > 1e-9) { x /= norm; y /= norm; z /= norm; }*/
            x = Math.Max(-1, Math.Min(1, x));
            y = Math.Max(-1, Math.Min(1, y));
            z = Math.Max(-1, Math.Min(1, z));
            

            SetPoint(EstimatedPoint, x, y, z);
        }

        private void SetPoint(SphereVisual3D point, double x, double y, double z)
        {
            double norm = Math.Sqrt(x * x + y * y + z * z);

            // If it's basically the center, push it slightly forward so it's visible
            if (norm < 1e-6)
            {
                point.Center = new Point3D(0, 0, 0.06); // small offset toward camera
                return;
            }

            //r = 1.0 + 0.105 = 1.105
            double r = SphereRadius + point.Radius * 1.05;
            point.Center = new Point3D(r * x, r * y, r * z);
        }


        private (double x, double y, double z) BlochFromState(Complex a, Complex b)
        {
            Complex abstar = a * Complex.Conjugate(b); //b∗=x−yi(flip the sign of imaginary part)

            double x = 2.0 * abstar.Real;
            double y = -2.0 * abstar.Imaginary;
            double z = (a.Magnitude * a.Magnitude) - (b.Magnitude * b.Magnitude);

            double norm = Math.Sqrt(x * x + y * y + z * z);
            if (norm > 1e-9) { x /= norm; y /= norm; z /= norm; }

            return (x, y, z);
        }

        private static Point3DCollection CreateCirclePath(double radius, int segments)
        {
            var points = new Point3DCollection();
            for (int i = 0; i < segments; i++)
            {
                double angle = 2.0 * Math.PI * i / segments;
                points.Add(new Point3D(radius * Math.Cos(angle), radius * Math.Sin(angle), 0));
            }
            return points;
        }
    }
}
