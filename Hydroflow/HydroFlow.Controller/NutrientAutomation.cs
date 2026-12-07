
using System;
using HydroFlow.Core;

namespace HydroFlow.Controller
{
    public class NutrientAutomation
    {
        private const string NutrientId = "EC-01";
        private const double LowThreshold = 1.5;

        private readonly CommandInvoker _invoker;
        private readonly Actuator _pump;
        private readonly double _onSetting;
        private readonly Func<DateTime> _clock;

        private readonly TimeSpan _cooldown;
        private readonly TimeSpan _maxDoseDuration =
            TimeSpan.FromSeconds(10);

        private bool _manualOverride;
        private bool _runningOwnCommand;
        private bool _doseCompleted;

        private DateTime? _doseStartTime;
        private DateTime? _lastDoseEndTime;

        public NutrientAutomation(
            IMessageBus bus,
            CommandInvoker invoker,
            Actuator pump,
            double onSetting = 50,
            Func<DateTime>? clock = null,
            double cooldownSeconds = 30)
        {
            ArgumentNullException.ThrowIfNull(bus);

            _invoker = invoker ??
                throw new ArgumentNullException(nameof(invoker));

            _pump = pump ??
                throw new ArgumentNullException(nameof(pump));

            if (!double.IsFinite(cooldownSeconds) ||
                cooldownSeconds <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(cooldownSeconds));
            }

            _onSetting = onSetting;

            _clock = clock ?? (() => DateTime.UtcNow);

            _cooldown = TimeSpan.FromSeconds(cooldownSeconds);

            bus.Subscribe(OnPacketReceived);
        }

        private void OnPacketReceived(TelemetryPacket packet)
        {
            // Detect manual operator commands.
            if (packet.Type == "Command" &&
                packet.DeviceId == _pump.DeviceId)
            {
                if (!_runningOwnCommand)
                {
                    if (_doseStartTime.HasValue || !_pump.IsOn)
                    {
                        _lastDoseEndTime = _clock();
                    }

                    _manualOverride = true;
                    _doseStartTime = null;
                }

                return;
            }

            // Only process nutrient sensor readings.
            if (packet.Type != "Sensor" ||
                packet.DeviceId != NutrientId)
                return;

            DateTime now = _clock();

            // Stop automatic dosing when EC recovers.
            if (packet.Value >= LowThreshold)
            {
                if (!_manualOverride && _pump.IsOn)
                {
                    StopDose(now);
                }

                _manualOverride = false;
                _doseCompleted = false;
                _doseStartTime = null;

                return;
            }

            // Respect manual operator commands.
            if (_manualOverride)
                return;

            // Stop dosing after the maximum duration.
            if (_doseStartTime.HasValue &&
                now - _doseStartTime.Value >= _maxDoseDuration)
            {
                StopDose(now);

                _doseCompleted = true;

                return;
            }

            // HF-12: Prevent another automatic dose
            // until the configured cooldown has elapsed.
            if (_lastDoseEndTime.HasValue &&
                now - _lastDoseEndTime.Value < _cooldown)
            {
                return;
            }

            // Preserve one dose per low EC condition.
            if (!_doseCompleted && !_pump.IsOn)
            {
                _doseStartTime = now;

                RunCommand(true, _onSetting);
            }
        }

        private void StopDose(DateTime now)
        {
            RunCommand(false, 0);

            _lastDoseEndTime = now;
            _doseStartTime = null;
        }

        private void RunCommand(bool on, double setting)
        {
            _runningOwnCommand = true;

            try
            {
                _invoker.Run(new ActuatorCommand(
                    _pump, on, setting));
            }
            finally
            {
                _runningOwnCommand = false;
            }
        }
    }
}
