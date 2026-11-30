using System;
using HydroFlow.Core;


namespace HydroFlow.Controller
{
    /*
     * Purpose: Opens the water valve when the water level alarm starts and closes it when
     * the level is back to normal, through the Command pattern (US-6).
     */
    public class RefillAutomation
    {
        private const string LevelDeviceId = "WL-01";

        private readonly CommandInvoker _invoker;
        private readonly Actuator _valve;
        private readonly double _onSetting;

        public RefillAutomation(IMessageBus bus, CommandInvoker invoker, Actuator valve, double onSetting = 1)
        {
            ArgumentNullException.ThrowIfNull(bus);
            _invoker = invoker ?? throw new ArgumentNullException(nameof(invoker));
            _valve = valve ?? throw new ArgumentNullException(nameof(valve));
            _onSetting = onSetting;

            bus.Subscribe(OnPacketReceived);
        }

        private void OnPacketReceived(TelemetryPacket packet)
        {
            // Only the water level's Alarm packets matter here.
            if (packet.Type != "Alarm" || packet.DeviceId != LevelDeviceId)
                return;

            if (packet.Status != DeviceStatus.Normal && !_valve.IsOn)
                _invoker.Run(new ActuatorCommand(_valve, true, _onSetting));
            else if (packet.Status == DeviceStatus.Normal && _valve.IsOn)
                _invoker.Run(new ActuatorCommand(_valve, false, 0));
        }
    }
}