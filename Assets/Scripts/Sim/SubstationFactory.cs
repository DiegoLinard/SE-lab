using System.Collections.Generic;

namespace SELab.Sim
{
    /// <summary>
    /// Constructs pre-configured substation topologies.
    /// </summary>
    public static class SubstationFactory
    {
        public static SubstationEngine CreateSlice1Station()
        {
            List<BusNode> nodes = new List<BusNode>
            {
                new BusNode(
                    id: "SRC_69KV",
                    displayName: "69 kV Grid Incomer",
                    nominalVoltageKv: 69.0,
                    isSource: true,
                    sourceVoltagePu: 1.00),
                new BusNode(
                    id: "NODE_HV_LINE",
                    displayName: "69 kV Line Bay Junction",
                    nominalVoltageKv: 69.0),
                new BusNode(
                    id: "NODE_TR1_HV",
                    displayName: "TR-1 Primary Terminal (69 kV)",
                    nominalVoltageKv: 69.0),
                new BusNode(
                    id: "NODE_TR1_LV",
                    displayName: "TR-1 Secondary Terminal (13.8 kV)",
                    nominalVoltageKv: 13.8),
                new BusNode(
                    id: "BUS_A_13KV",
                    displayName: "13.8 kV Main Bus A",
                    nominalVoltageKv: 13.8),
                new BusNode(
                    id: "NODE_F1_LOAD",
                    displayName: "Feeder F1 Urban Load",
                    nominalVoltageKv: 13.8,
                    loadActivePowerMw: 4.5,
                    loadPowerFactor: 0.90),
                new BusNode(
                    id: "GND",
                    displayName: "Station Earth Ground",
                    nominalVoltageKv: 0.0,
                    isGround: true)
            };

            List<SwitchDevice> switches = new List<SwitchDevice>
            {
                new SwitchDevice(
                    id: "89-L1",
                    deviceType: SwitchDeviceType.Disconnector,
                    fromNodeId: "SRC_69KV",
                    toNodeId: "NODE_HV_LINE",
                    initialState: SwitchState.Closed,
                    ratedCurrentAmps: 600.0,
                    nameplate: new EquipmentNameplate(
                        equipmentId: "89-L1",
                        displayName: "69 kV Line Disconnector",
                        ansiCode: "89",
                        ratedVoltage: "72.5 kV max / 69 kV nom",
                        ratedPowerOrCurrent: "600 A continuous",
                        impedanceSpec: "No-load air-break",
                        engineeringNote: "Provides visible air-gap isolation. Must ONLY operate when 52-L1 is OPEN and current <= 0.5 A.")),
                new SwitchDevice(
                    id: "52-L1",
                    deviceType: SwitchDeviceType.CircuitBreaker,
                    fromNodeId: "NODE_HV_LINE",
                    toNodeId: "NODE_TR1_HV",
                    initialState: SwitchState.Closed,
                    ratedCurrentAmps: 1250.0,
                    nameplate: new EquipmentNameplate(
                        equipmentId: "52-L1",
                        displayName: "69 kV SF6 Circuit Breaker",
                        ansiCode: "52",
                        ratedVoltage: "72.5 kV / 69 kV nom",
                        ratedPowerOrCurrent: "1250 A / 31.5 kA interrupting",
                        impedanceSpec: "SF6 gas-insulated",
                        engineeringNote: "Primary HV fault & load-interrupting breaker protecting TR-1.")),
                new SwitchDevice(
                    id: "89G-HV",
                    deviceType: SwitchDeviceType.EarthingSwitch,
                    fromNodeId: "NODE_TR1_HV",
                    toNodeId: "GND",
                    initialState: SwitchState.Open,
                    ratedCurrentAmps: 600.0,
                    nameplate: new EquipmentNameplate(
                        equipmentId: "89G-HV",
                        displayName: "69 kV Maintenance Earthing Switch",
                        ansiCode: "89G",
                        ratedVoltage: "72.5 kV class",
                        ratedPowerOrCurrent: "600 A / 31.5 kA short-time",
                        impedanceSpec: "Solidly earthed blade",
                        engineeringNote: "Grounds NODE_TR1_HV for safe maintenance. Requires 89-L1, 52-L1, and 52-T1 OPEN.")),
                new SwitchDevice(
                    id: "52-T1",
                    deviceType: SwitchDeviceType.CircuitBreaker,
                    fromNodeId: "NODE_TR1_LV",
                    toNodeId: "BUS_A_13KV",
                    initialState: SwitchState.Closed,
                    ratedCurrentAmps: 1250.0,
                    nameplate: new EquipmentNameplate(
                        equipmentId: "52-T1",
                        displayName: "13.8 kV Transformer Secondary Breaker",
                        ansiCode: "52",
                        ratedVoltage: "15 kV / 13.8 kV nom",
                        ratedPowerOrCurrent: "1250 A / 25 kA interrupting",
                        impedanceSpec: "Vacuum interrupter",
                        engineeringNote: "Isolates TR-1 secondary from 13.8 kV Bus A to prevent LV backfeed.")),
                new SwitchDevice(
                    id: "52-F1",
                    deviceType: SwitchDeviceType.CircuitBreaker,
                    fromNodeId: "BUS_A_13KV",
                    toNodeId: "NODE_F1_LOAD",
                    initialState: SwitchState.Closed,
                    ratedCurrentAmps: 630.0,
                    nameplate: new EquipmentNameplate(
                        equipmentId: "52-F1",
                        displayName: "13.8 kV Urban Feeder 1 Breaker",
                        ansiCode: "52",
                        ratedVoltage: "15 kV / 13.8 kV nom",
                        ratedPowerOrCurrent: "630 A / 25 kA interrupting",
                        impedanceSpec: "Vacuum interrupter",
                        engineeringNote: "Feeds 4.5 MW urban load at 0.90 PF lagging."))
            };

            List<TransformerDevice> transformers = new List<TransformerDevice>
            {
                new TransformerDevice(
                    id: "TR-1",
                    primaryNodeId: "NODE_TR1_HV",
                    secondaryNodeId: "NODE_TR1_LV",
                    ratedPowerMva: 10.0,
                    nominalPrimaryKv: 69.0,
                    nominalSecondaryKv: 13.8,
                    impedancePercent: 7.5,
                    xOverRRatio: 10.0,
                    initialTapPosition: 0,
                    nameplate: new EquipmentNameplate(
                        equipmentId: "TR-1",
                        displayName: "Power Transformer 1 (10 MVA)",
                        ansiCode: "TR",
                        ratedVoltage: "69.0 / 13.8 kV (Dyn1)",
                        ratedPowerOrCurrent: "10.0 MVA ONAN/ONAF",
                        impedanceSpec: "Z = 7.5%, X/R = 10, OLTC +/-10% (17 taps: -8 to +8 @ 1.25%)",
                        engineeringNote: "Regulates 13.8 kV Bus A under load via On-Load Tap Changer."))
            };

            return new SubstationEngine(nodes, switches, transformers);
        }
    }
}
