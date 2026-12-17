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

        public static SubstationEngine CreateSlice2Station()
        {
            List<BusNode> nodes = new List<BusNode>
            {
                new BusNode(
                    id: "SRC_69KV_1",
                    displayName: "69 kV Grid Incomer 1",
                    nominalVoltageKv: 69.0,
                    isSource: true,
                    sourceVoltagePu: 1.00),
                new BusNode(
                    id: "SRC_69KV_2",
                    displayName: "69 kV Grid Incomer 2",
                    nominalVoltageKv: 69.0,
                    isSource: true,
                    sourceVoltagePu: 1.00),
                new BusNode(
                    id: "NODE_HV_LINE_1",
                    displayName: "69 kV Bay 1 Junction",
                    nominalVoltageKv: 69.0),
                new BusNode(
                    id: "NODE_HV_LINE_2",
                    displayName: "69 kV Bay 2 Junction",
                    nominalVoltageKv: 69.0),
                new BusNode(
                    id: "NODE_TR1_HV",
                    displayName: "TR-1 Primary Terminal (69 kV)",
                    nominalVoltageKv: 69.0),
                new BusNode(
                    id: "NODE_TR2_HV",
                    displayName: "TR-2 Primary Terminal (69 kV)",
                    nominalVoltageKv: 69.0),
                new BusNode(
                    id: "NODE_TR1_LV",
                    displayName: "TR-1 Secondary Terminal (13.8 kV)",
                    nominalVoltageKv: 13.8),
                new BusNode(
                    id: "NODE_TR2_LV",
                    displayName: "TR-2 Secondary Terminal (13.8 kV)",
                    nominalVoltageKv: 13.8),
                new BusNode(
                    id: "BUS_A_13KV",
                    displayName: "13.8 kV Main Bus A",
                    nominalVoltageKv: 13.8),
                new BusNode(
                    id: "BUS_B_13KV",
                    displayName: "13.8 kV Main Bus B",
                    nominalVoltageKv: 13.8),
                new BusNode(
                    id: "NODE_F1_LOAD",
                    displayName: "Feeder F1 Urban Load",
                    nominalVoltageKv: 13.8,
                    loadActivePowerMw: 4.5,
                    loadPowerFactor: 0.90),
                new BusNode(
                    id: "NODE_F2_LOAD",
                    displayName: "Feeder F2 Industrial Load",
                    nominalVoltageKv: 13.8,
                    loadActivePowerMw: 5.5,
                    loadPowerFactor: 0.78),
                new BusNode(
                    id: "NODE_F3_CAP",
                    displayName: "Feeder F3 Switched Capacitor Bank",
                    nominalVoltageKv: 13.8,
                    loadActivePowerMw: 0.0,
                    loadPowerFactor: 1.0,
                    fixedReactivePowerMvar: -2.4),
                new BusNode(
                    id: "NODE_F4_AUX",
                    displayName: "Feeder F4 Station Auxiliary Services",
                    nominalVoltageKv: 13.8,
                    loadActivePowerMw: 0.15,
                    loadPowerFactor: 0.95),
                new BusNode(
                    id: "GND",
                    displayName: "Station Earth Ground",
                    nominalVoltageKv: 0.0,
                    isGround: true),
                new BusNode(
                    id: "SRC_DC_125V",
                    displayName: "125 V DC Station Battery Bank",
                    nominalVoltageKv: 0.125,
                    isSource: true,
                    sourceVoltagePu: 1.00,
                    isDc: true),
                new BusNode(
                    id: "BUS_DC_125V",
                    displayName: "125 V DC Control Power Bus",
                    nominalVoltageKv: 0.125,
                    isDc: true)
            };

            List<SwitchDevice> switches = new List<SwitchDevice>
            {
                // 69 kV HV Bay 1 & Bay 2
                new SwitchDevice(
                    id: "89-L1",
                    deviceType: SwitchDeviceType.Disconnector,
                    fromNodeId: "SRC_69KV_1",
                    toNodeId: "NODE_HV_LINE_1",
                    initialState: SwitchState.Closed,
                    ratedCurrentAmps: 600.0,
                    nameplate: new EquipmentNameplate(
                        equipmentId: "89-L1",
                        displayName: "69 kV Line 1 Disconnector",
                        ansiCode: "89",
                        ratedVoltage: "72.5 kV max / 69 kV nom",
                        ratedPowerOrCurrent: "600 A continuous",
                        impedanceSpec: "No-load air-break",
                        engineeringNote: "Isolates Incomer 1. Must ONLY operate when 52-L1 is OPEN and current <= 0.5 A.")),
                new SwitchDevice(
                    id: "89-L2",
                    deviceType: SwitchDeviceType.Disconnector,
                    fromNodeId: "SRC_69KV_2",
                    toNodeId: "NODE_HV_LINE_2",
                    initialState: SwitchState.Closed,
                    ratedCurrentAmps: 600.0,
                    nameplate: new EquipmentNameplate(
                        equipmentId: "89-L2",
                        displayName: "69 kV Line 2 Disconnector",
                        ansiCode: "89",
                        ratedVoltage: "72.5 kV max / 69 kV nom",
                        ratedPowerOrCurrent: "600 A continuous",
                        impedanceSpec: "No-load air-break",
                        engineeringNote: "Isolates Incomer 2. Must ONLY operate when 52-L2 is OPEN and current <= 0.5 A."),
                    hasLooseClampFault: true),
                new SwitchDevice(
                    id: "89-S",
                    deviceType: SwitchDeviceType.Disconnector,
                    fromNodeId: "NODE_HV_LINE_1",
                    toNodeId: "NODE_HV_LINE_2",
                    initialState: SwitchState.Open,
                    ratedCurrentAmps: 1200.0,
                    nameplate: new EquipmentNameplate(
                        equipmentId: "89-S",
                        displayName: "69 kV HV Bus Sectionalizer",
                        ansiCode: "89",
                        ratedVoltage: "72.5 kV max / 69 kV nom",
                        ratedPowerOrCurrent: "1200 A continuous",
                        impedanceSpec: "No-load air-break",
                        engineeringNote: "Links Bay 1 and Bay 2 on the 69 kV side. Blocked if operating would make or break > 0.5 A.")),
                new SwitchDevice(
                    id: "52-L1",
                    deviceType: SwitchDeviceType.CircuitBreaker,
                    fromNodeId: "NODE_HV_LINE_1",
                    toNodeId: "NODE_TR1_HV",
                    initialState: SwitchState.Closed,
                    ratedCurrentAmps: 1250.0,
                    nameplate: new EquipmentNameplate(
                        equipmentId: "52-L1",
                        displayName: "69 kV Bay 1 SF6 Circuit Breaker",
                        ansiCode: "52",
                        ratedVoltage: "72.5 kV / 69 kV nom",
                        ratedPowerOrCurrent: "1250 A / 31.5 kA interrupting",
                        impedanceSpec: "SF6 gas-insulated (125 V DC trip/close)",
                        engineeringNote: "Primary HV fault & load-interrupting breaker protecting TR-1.")),
                new SwitchDevice(
                    id: "52-L2",
                    deviceType: SwitchDeviceType.CircuitBreaker,
                    fromNodeId: "NODE_HV_LINE_2",
                    toNodeId: "NODE_TR2_HV",
                    initialState: SwitchState.Closed,
                    ratedCurrentAmps: 1250.0,
                    nameplate: new EquipmentNameplate(
                        equipmentId: "52-L2",
                        displayName: "69 kV Bay 2 SF6 Circuit Breaker",
                        ansiCode: "52",
                        ratedVoltage: "72.5 kV / 69 kV nom",
                        ratedPowerOrCurrent: "1250 A / 31.5 kA interrupting",
                        impedanceSpec: "SF6 gas-insulated (125 V DC trip/close)",
                        engineeringNote: "Primary HV fault & load-interrupting breaker protecting TR-2.")),
                new SwitchDevice(
                    id: "89G-HV1",
                    deviceType: SwitchDeviceType.EarthingSwitch,
                    fromNodeId: "NODE_TR1_HV",
                    toNodeId: "GND",
                    initialState: SwitchState.Open,
                    ratedCurrentAmps: 600.0,
                    nameplate: new EquipmentNameplate(
                        equipmentId: "89G-HV1",
                        displayName: "69 kV TR-1 Earthing Switch",
                        ansiCode: "89G",
                        ratedVoltage: "72.5 kV class",
                        ratedPowerOrCurrent: "600 A / 31.5 kA short-time",
                        impedanceSpec: "Solidly earthed blade",
                        engineeringNote: "Grounds NODE_TR1_HV for maintenance. Requires 89-L1, 89-S, 52-L1, and 52-T1 OPEN.")),
                new SwitchDevice(
                    id: "89G-HV2",
                    deviceType: SwitchDeviceType.EarthingSwitch,
                    fromNodeId: "NODE_TR2_HV",
                    toNodeId: "GND",
                    initialState: SwitchState.Open,
                    ratedCurrentAmps: 600.0,
                    nameplate: new EquipmentNameplate(
                        equipmentId: "89G-HV2",
                        displayName: "69 kV TR-2 Earthing Switch",
                        ansiCode: "89G",
                        ratedVoltage: "72.5 kV class",
                        ratedPowerOrCurrent: "600 A / 31.5 kA short-time",
                        impedanceSpec: "Solidly earthed blade",
                        engineeringNote: "Grounds NODE_TR2_HV for maintenance. Requires 89-L2, 89-S, 52-L2, and 52-T2 OPEN.")),

                // 13.8 kV MV Bus & Tie
                new SwitchDevice(
                    id: "52-T1",
                    deviceType: SwitchDeviceType.CircuitBreaker,
                    fromNodeId: "NODE_TR1_LV",
                    toNodeId: "BUS_A_13KV",
                    initialState: SwitchState.Closed,
                    ratedCurrentAmps: 1250.0,
                    nameplate: new EquipmentNameplate(
                        equipmentId: "52-T1",
                        displayName: "13.8 kV TR-1 Secondary Breaker",
                        ansiCode: "52",
                        ratedVoltage: "15 kV / 13.8 kV nom",
                        ratedPowerOrCurrent: "1250 A / 25 kA interrupting",
                        impedanceSpec: "Vacuum interrupter (125 V DC)",
                        engineeringNote: "Connects TR-1 secondary to 13.8 kV Bus A.")),
                new SwitchDevice(
                    id: "52-T2",
                    deviceType: SwitchDeviceType.CircuitBreaker,
                    fromNodeId: "NODE_TR2_LV",
                    toNodeId: "BUS_B_13KV",
                    initialState: SwitchState.Closed,
                    ratedCurrentAmps: 1250.0,
                    nameplate: new EquipmentNameplate(
                        equipmentId: "52-T2",
                        displayName: "13.8 kV TR-2 Secondary Breaker",
                        ansiCode: "52",
                        ratedVoltage: "15 kV / 13.8 kV nom",
                        ratedPowerOrCurrent: "1250 A / 25 kA interrupting",
                        impedanceSpec: "Vacuum interrupter (125 V DC)",
                        engineeringNote: "Connects TR-2 secondary to 13.8 kV Bus B.")),
                new SwitchDevice(
                    id: "52-T",
                    deviceType: SwitchDeviceType.CircuitBreaker,
                    fromNodeId: "BUS_A_13KV",
                    toNodeId: "BUS_B_13KV",
                    initialState: SwitchState.Open,
                    ratedCurrentAmps: 1250.0,
                    nameplate: new EquipmentNameplate(
                        equipmentId: "52-T",
                        displayName: "13.8 kV Bus-Tie Breaker",
                        ansiCode: "52",
                        ratedVoltage: "15 kV / 13.8 kV nom",
                        ratedPowerOrCurrent: "1250 A / 25 kA interrupting",
                        impedanceSpec: "Vacuum interrupter (125 V DC)",
                        engineeringNote: "Links Bus A and Bus B for N-1 transfer or parallel transformer operation. Match OLTC taps before paralleling to avoid circulating Mvar.")),

                // 13.8 kV Feeders F1 - F4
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
                        engineeringNote: "Feeds 4.5 MW urban load at 0.90 PF lagging.")),
                new SwitchDevice(
                    id: "52-F2",
                    deviceType: SwitchDeviceType.CircuitBreaker,
                    fromNodeId: "BUS_B_13KV",
                    toNodeId: "NODE_F2_LOAD",
                    initialState: SwitchState.Closed,
                    ratedCurrentAmps: 630.0,
                    nameplate: new EquipmentNameplate(
                        equipmentId: "52-F2",
                        displayName: "13.8 kV Industrial Feeder 2 Breaker",
                        ansiCode: "52",
                        ratedVoltage: "15 kV / 13.8 kV nom",
                        ratedPowerOrCurrent: "630 A / 25 kA interrupting",
                        impedanceSpec: "Vacuum interrupter",
                        engineeringNote: "Feeds 5.5 MW industrial induction motor load at 0.78 PF lagging.")),
                new SwitchDevice(
                    id: "52-F3",
                    deviceType: SwitchDeviceType.CircuitBreaker,
                    fromNodeId: "BUS_B_13KV",
                    toNodeId: "NODE_F3_CAP",
                    initialState: SwitchState.Open,
                    ratedCurrentAmps: 630.0,
                    nameplate: new EquipmentNameplate(
                        equipmentId: "52-F3",
                        displayName: "13.8 kV Capacitor Bank Breaker",
                        ansiCode: "52",
                        ratedVoltage: "15 kV / 13.8 kV nom",
                        ratedPowerOrCurrent: "630 A capacitive switching",
                        impedanceSpec: "2.4 Mvar shunt capacitor bank",
                        engineeringNote: "Injects 2.4 Mvar leading reactive power to correct PF, boost Bus B voltage, and reduce TR-2 loading.")),
                new SwitchDevice(
                    id: "52-F4",
                    deviceType: SwitchDeviceType.CircuitBreaker,
                    fromNodeId: "BUS_A_13KV",
                    toNodeId: "NODE_F4_AUX",
                    initialState: SwitchState.Closed,
                    ratedCurrentAmps: 400.0,
                    nameplate: new EquipmentNameplate(
                        equipmentId: "52-F4",
                        displayName: "13.8 kV Auxiliary Services Breaker",
                        ansiCode: "52",
                        ratedVoltage: "15 kV / 13.8 kV nom",
                        ratedPowerOrCurrent: "400 A / 25 kA interrupting",
                        impedanceSpec: "Station service transformer feeder",
                        engineeringNote: "Feeds 0.15 MW station auxiliary load (0.95 PF) including the 125 V DC battery charger.")),

                // 125 V DC Control Bus Main Breaker
                new SwitchDevice(
                    id: "DC-MAIN",
                    deviceType: SwitchDeviceType.DcBreaker,
                    fromNodeId: "SRC_DC_125V",
                    toNodeId: "BUS_DC_125V",
                    initialState: SwitchState.Closed,
                    ratedCurrentAmps: 100.0,
                    nameplate: new EquipmentNameplate(
                        equipmentId: "DC-MAIN",
                        displayName: "125 V DC Station Battery Main Breaker",
                        ansiCode: "72",
                        ratedVoltage: "125 V DC",
                        ratedPowerOrCurrent: "100 A DC",
                        impedanceSpec: "Molded-case DC breaker",
                        engineeringNote: "Supplies 125 V DC trip/close coil power to all 52-* circuit breakers. Opening DC-MAIN disables electrical breaker operation."))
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
                        engineeringNote: "Feeds Bus A. Must match TR-2 tap position when paralleled via 52-T to prevent circulating reactive current.")),
                new TransformerDevice(
                    id: "TR-2",
                    primaryNodeId: "NODE_TR2_HV",
                    secondaryNodeId: "NODE_TR2_LV",
                    ratedPowerMva: 10.0,
                    nominalPrimaryKv: 69.0,
                    nominalSecondaryKv: 13.8,
                    impedancePercent: 7.5,
                    xOverRRatio: 10.0,
                    initialTapPosition: 0,
                    nameplate: new EquipmentNameplate(
                        equipmentId: "TR-2",
                        displayName: "Power Transformer 2 (10 MVA)",
                        ansiCode: "TR",
                        ratedVoltage: "69.0 / 13.8 kV (Dyn1)",
                        ratedPowerOrCurrent: "10.0 MVA ONAN/ONAF",
                        impedanceSpec: "Z = 7.5%, X/R = 10, OLTC +/-10% (17 taps: -8 to +8 @ 1.25%)",
                        engineeringNote: "Feeds Bus B. Must match TR-1 tap position when paralleled via 52-T to prevent circulating reactive current."))
            };

            return new SubstationEngine(nodes, switches, transformers);
        }
    }
}
