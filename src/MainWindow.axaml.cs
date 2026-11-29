using Avalonia.Controls;
using Avalonia.Metadata;
using DefaultNamespace;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Avalonia.Interactivity;
using Avalonia.Input;

namespace SpaceTraffic
{
    public partial class MainWindow : Window
    {
        private readonly double[] speeds = { 0.25, 0.5, 1, 2, 5, 10 };
        private int speedIndex = 2; // 1
        /// <summary>
        /// Initializes new MainWindow without any specified scenario
        /// </summary>
        public MainWindow()
        {
            InitializeComponent();
        }

        /// <summary>
        /// Initializes new MainWindow with specified scenario
        /// </summary>
        /// <param name="scenario">name of the scenario</param>
        public MainWindow(string scenario) : this()
        {
            //TODO: load scenario, or throw an exception if it does not exist
            string path = Path.Combine(AppContext.BaseDirectory, "data", scenario);

            if (!File.Exists(path))
            {
                throw new FileNotFoundException($"Scénář '{scenario}' nebylo nalezeno");
            }

            var data = ScenarioLoader.Load(path);
            View.SetData(data.Bodies, data.Ships, data.Destinations);
            View.Start();

            View.BodyClicked += body =>
            {
                Chart.SetBody(body);
                ChartPanel.IsVisible = true;
            };
        }

        private void OnCloseChart(object? sender, RoutedEventArgs e)
        {
            ChartPanel.IsVisible = false;
        }

        private void OnPause (object? sender, RoutedEventArgs e)
        {
            bool paused = View.TogglePause();
            PauseButton.Content = paused ? "Spustit" : "Pozastavit";
        }

        private void OnSlower(object? sender, RoutedEventArgs e)
        {
            if(speedIndex > 0)
            {
                speedIndex--;
            }
            ApplySpeed();
        }

        private void OnFaster(object? sender, RoutedEventArgs e)
        {
            if (speedIndex < speeds.Length - 1)
            {
                speedIndex++;
            }
            ApplySpeed();
        }

        private void ApplySpeed()
        {
            View.SetSpeed(speeds[speedIndex]);
            SpeedText.Text = $"{speeds[speedIndex]}×";
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.Key == Key.M)
            {
                View.ToggleHeatMap();
            }
        }
    }

}