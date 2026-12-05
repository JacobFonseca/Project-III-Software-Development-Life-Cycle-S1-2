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

        private bool _manualOverride;
        private bool _runningOwnCommand;
        private bool _doseCompleted;

        private DateTime? _doseStartTime;

        // Maximum automatic dosing duration.
        private readonly TimeSpan _maxDoseDuration =
            TimeSpan.FromSeconds(10);

        public NutrientAutomation(
      IMessageBus bus,
      CommandInvoker invoker,
      Actuator pump,
      double onSetting = 50,
      Func<DateTime>? clock = null)
        {
            ArgumentNullException.ThrowIfNull(bus);

            _invoker = invoker ??
                throw new ArgumentNullException(nameof(invoker));

            _pump = pump ??
                throw new ArgumentNullException(nameof(pump));

            _onSetting = onSetting;

            _clock = clock ?? (() => DateTime.UtcNow);

            bus.Subscribe(OnPacketReceived);
        }

        private void OnPacketReceived(TelemetryPacket packet)
        {
            // Detect manual commands from the operator.
            if (packet.Type == "Command" &&
                packet.DeviceId == _pump.DeviceId)
            {
                if (!_runningOwnCommand)
                {
                    _manualOverride = true;
                    _doseStartTime = null;
                }

                return;
            }

            // Only process nutrient sensor readings.
            if (packet.Type != "Sensor" ||
                packet.DeviceId != NutrientId)
                return;

            // Reset automation when nutrient levels recover.
            if (packet.Value >= LowThreshold)
            {
                if (!_manualOverride && _pump.IsOn)
                    RunCommand(false, 0);

                _manualOverride = false;
                _doseCompleted = false;
                _doseStartTime = null;

                return;
            }

            // Respect the operator's manual commands.
            if (_manualOverride)
                return;

            // Stop dosing when the time limit is reached.
            if (_doseStartTime.HasValue &&
                DateTime.UtcNow - _doseStartTime.Value
                    >= _maxDoseDuration)
            {
                RunCommand(false, 0);

                _doseCompleted = true;
                _doseStartTime = null;

                return;
            }

            // Start dosing only once per low EC condition.
            if (!_doseCompleted && !_pump.IsOn)
            {
                _doseStartTime = DateTime.UtcNow;

                RunCommand(true, _onSetting);
            }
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