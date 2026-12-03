using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace AgentHud
{
    /// <summary>
    /// 动画推进与渲染钩子：把状态换成画面上的动效。
    /// </summary>
    public sealed partial class HudWindow
    {
        void Animate(double dt)
        {
            _pulse = Math.Max(0, _pulse - dt * 0.9);
            _halo.Burst = Math.Max(0, _halo.Burst - dt * 0.55);
            _halo.SpokeLife = Math.Max(0, _halo.SpokeLife - dt * 0.9);
            _halo.T += dt;
            _halo.Pulse = _pulse;
            _halo.Speed += (_speedTarget - _halo.Speed) * Math.Min(1, dt * 2.0);
            _halo.InvalidateVisual();

            _gauge.Advance(dt);
            _wave.Push(Clamp01(_store.Current.TokPerSec / 260.0));
            _wave.Step(dt);

            if (_ui.TickerShift != null && _ui.TickerHost.ActualWidth > 0)
            {
                _ui.TickerShift.X -= dt * (16.0 + 46.0 * Math.Min(1.6, _halo.Speed));
                double limit = _ui.Ticker.ActualWidth + 40;
                if (_ui.TickerShift.X < -limit)
                    _ui.TickerShift.X = Math.Max(60, _ui.TickerHost.ActualWidth);
            }

            if (_flashLayer != null && _flash > 0.001)
            {
                _flash = Math.Max(0, _flash - dt * 2.8);
                _flashLayer.Opacity = _flash;
            }
            else if (_flashLayer != null && _flashLayer.Opacity > 0)
            {
                _flashLayer.Opacity = 0;
            }

            bool live = _halo.Status == HudStatus.Thinking || _halo.Status == HudStatus.Tool;
            if (_ui.StatusDot != null)
                _ui.StatusDot.Opacity = live ? 0.55 + 0.45 * Math.Cos(_halo.T * 4.2) : 0.45;
        }

        void OnCharge(int percent)
        {
            _halo.Charge = percent / 100.0;
            _halo.StatusText = "UPLINK " + percent + "%";
            _halo.InvalidateVisual();
        }

        void OnFlash(double strength) { Flash(strength); }

        void OnBurst() { _halo.Burst = 1.0; }

        void Flash(double strength)
        {
            _flash = Math.Max(_flash, strength);
        }

        void FlashRefuse()
        {
            if (_flashLayer == null) return;
            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(90) };
            int n = 0;
            timer.Tick += (s, e) =>
            {
                n++;
                _flashLayer.Background = new SolidColorBrush(Palette.Refuse);
                _flashLayer.Opacity = (n % 2 == 1) ? 0.22 : 0.0;
                if (n >= 6)
                {
                    timer.Stop();
                    _flashLayer.Background = Brushes.White;
                    _flashLayer.Opacity = 0;
                }
            };
            timer.Start();
        }

        void ReceiveFx(string summary)
        {
            if (string.IsNullOrEmpty(summary)) return;
            _lastSummary = summary;
            _summaryUntil = DateTime.UtcNow.AddSeconds(20);
            _ui.SumText.Text = summary;
            _ui.SumText.Foreground = Palette.WorkBrush;
            _ui.SumAt.Text = DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture) + "  RECEIVED";
            _halo.Burst = 1.0;
        }

        public void SimSummary(string summary) { ReceiveFx(summary); }

        public void ForceFx(double charge, double burst)
        {
            if (charge > 0) { _halo.Charge = charge; _halo.StatusText = "UPLINK " + (int)(charge * 100) + "%"; }
            if (burst > 0) _halo.Burst = burst;
            _halo.InvalidateVisual();
        }

        public void RenderTick(int frames, double dt)
        {
            for (int i = 0; i < frames; i++)
            {
                _halo.T += dt;
                _halo.Speed = _speedTarget;
                _pulse = Math.Max(0, _pulse - dt * 1.1);
                _halo.Pulse = _pulse;
                _gauge.Advance(dt);
                _wave.Push(Clamp01(_store.Current.TokPerSec / 260.0));
                _wave.Step(dt);
            }
            _halo.InvalidateVisual();
        }
    }
}