# Porsche 718 (982) CAN IDs

Broadcast CAN message IDs for the Porsche 718 Boxster / Cayman (982,
2017 onwards), collected from published owner reverse-engineering work.

> **Status: collected, not independently verified.** Every entry comes from
> the public sources listed at the bottom. The **Src** column shows which
> source reported each signal; signals reported by both are the most
> trustworthy. Check each one against a known reading before relying on it.

See also: [981 CAN IDs and PASM diagnostic identifiers](981-can-pids.md).

## Contents

- [Buses and wiring](#buses-and-wiring)
- [Signal format](#signal-format)
- [Broadcast messages](#broadcast-messages)
- [RaceChrono equations](#racechrono-equations)
- [Reading with an OBDLink adapter](#reading-with-an-obdlink-adapter)
- [Differences between sources](#differences-between-sources)
- [Not available](#not-available)
- [Sources](#sources)

## Buses and wiring

The OBD2 port carries only the diagnostic bus, which has no broadcast traffic.
Both sources tapped a bus directly:

| Source | Bus | Where | Wires as described by the source |
|---|---|---|---|
| **K** | CAN Drive | At the CAN gateway, pin 16 | Brown/black pair (high), brown/brown pair (low). A second pair in the same colours runs to the OBD2 port and carries no data. |
| **S** | CAN Chassis | Bundle beside the electric parking brake controller, right side of the rear trunk | Orange/red (high), orange/brown (low) |

Both buses carry the same message set for the signals listed here.

Bus speed: 500 kbit/s (stated by K).

Tap without adding termination, keep the stub short and twisted, and listen
only.

## Signal format

All messages are 8 bytes. All signals are unsigned, Intel (little-endian) bit
order. `Start` and `Len` are the DBC start bit and bit length.

```
value = raw * factor + offset
```

**Src:** `K` = planetkris (2018 Cayman, Drive bus) · `S` = Rennlist post
(718 Boxster, Chassis bus). S states that 28 of its 69 signals are validated
and 37 are documented but unconfirmed, without marking which are which.

## Broadcast messages

### 0x080 (128) — `Motor_01`

| Signal | Start | Len | Factor | Offset | Unit | Src |
|---|---|---|---|---|---|---|
| Driver torque request (raw) | 52 | 10 | 1 | 0 | | S |
| Kickdown | 62 | 1 | | | | S |

### 0x081 (129) — `Motor_02`

| Signal | Start | Len | Factor | Offset | Unit | Src |
|---|---|---|---|---|---|---|
| Target torque (raw) | 22 | 10 | 1 | 0 | | S |
| Actual torque (raw) | 32 | 10 | 1 | 0 | | S |
| Start/stop status | 44 | 2 | | | | S |
| Start/stop engine stop | 46 | 1 | | | | S |
| Start/stop restart | 47 | 1 | | | | S |
| Gear, manual gearbox | 49 | 4 | 1 | 0 | | K S |
| Start/stop driver request | 53 | 2 | | | | S |

Manual gear values: 0 stopped · 1–6 gear · 13 reverse · 14 not engaged.

### 0x082 (130) — `Getriebe_01`

| Signal | Start | Len | Factor | Offset | Unit | Src |
|---|---|---|---|---|---|---|
| Shift active | 12 | 1 | | | | S |
| PDK clutch state | 13 | 2 | | | | S |
| PDK torque request (raw) | 16 | 10 | 1 | 0 | | S |
| PDK shift state | 29 | 3 | | | | S |

### 0x086 (134) — `LWI_01` (steering)

| Signal | Start | Len | Factor | Offset | Unit | Src |
|---|---|---|---|---|---|---|
| Steering angle (magnitude) | 16 | 13 | 0.1 | 0 | deg | K S |
| Steering angle sign | 29 | 1 | | | | S |
| Steering rate sign | 30 | 1 | | | | S |
| Steering rate | 31 | 9 | 5 | 0 | deg/s | K S |

### 0x100 (256) — `ESP_01`

| Signal | Start | Len | Factor | Offset | Unit | Src |
|---|---|---|---|---|---|---|
| Vehicle speed | 32 | 16 | 0.01 | 0 | km/h | S |
| ABS active | 56 | 1 | | | | S |
| ASR active | 57 | 1 | | | | S |
| PSM active | 61 | 1 | | | | S |

### 0x101 (257) — `ESP_02`

| Signal | Start | Len | Factor | Offset | Unit | Src |
|---|---|---|---|---|---|---|
| Stationary | 15 | 1 | | | | S |
| Lateral acceleration | 16 | 8 | 0.01 | −1.27 | g | K S |
| Longitudinal acceleration | 24 | 10 | 0.03125 | −16 | m/s² | K S |
| Yaw rate (magnitude) | 40 | 14 | 0.01 | 0 | deg/s | K S |
| Yaw rate sign | 54 | 1 | | | | S |

### 0x102 (258) — `Getriebe_03`

| Signal | Start | Len | Factor | Offset | Unit | Src |
|---|---|---|---|---|---|---|
| Gear | 24 | 4 | 1 | 0 | | S |
| PDK gear | 28 | 4 | 1 | 0 | | K |
| PDK start/stop | 28 | 2 | | | | S |
| PDK selector (raw) | 44 | 4 | | | | S |
| PDK input shaft speed | 48 | 14 | 1 | 0 | rpm | S |
| PDK limp mode | 62 | 1 | | | | S |

PDK gear values (K): 1–7 gear · 8 reverse. K and S disagree about bits 28–31;
see [Differences between sources](#differences-between-sources).

### 0x103 (259) — `ESP_03` (wheel speeds)

| Signal | Start | Len | Factor | Offset | Unit | Src |
|---|---|---|---|---|---|---|
| Wheel speed front left | 16 | 12 | 0.1 | 0 | km/h | K S |
| Wheel speed front right | 28 | 12 | 0.1 | 0 | km/h | K S |
| Wheel speed rear left | 40 | 12 | 0.1 | 0 | km/h | K S |
| Wheel speed rear right | 52 | 12 | 0.1 | 0 | km/h | K S |

K uses a factor of 0.103.

### 0x104 (260) — `EPB_01`

| Signal | Start | Len | Factor | Offset | Unit | Src |
|---|---|---|---|---|---|---|
| Clutch pedal | 32 | 8 | 0.4 | −10 | % | K |
| Parking brake switch | 52 | 2 | | | | S |
| Parking brake status | 61 | 2 | | | | S |

### 0x105 (261) — `Motor_03`

| Signal | Start | Len | Factor | Offset | Unit | Src |
|---|---|---|---|---|---|---|
| Engine speed | 16 | 16 | 0.25 | 0 | rpm | K S |
| Brake switch 1 | 34 | 1 | | | | S |
| Brake switch 2 | 35 | 1 | | | | S |
| Engine running | 39 | 1 | | | | S |
| Idle target speed | 40 | 8 | 10 | 0 | rpm | S |
| Throttle / pedal position | 48 | 8 | 0.4 | 0 | % | K S |

A reader of K reports this value ranging only from 11 % to 87 %.

### 0x106 (262) — `ESP_05`

| Signal | Start | Len | Factor | Offset | Unit | Src |
|---|---|---|---|---|---|---|
| Brake pressure | 16 | 10 | 0.3 | −30 | bar | K S |
| Driver braking | 26 | 1 | | | | K S |
| Reverse detected | 39 | 1 | | | | S |
| Start/stop info | 42 | 2 | | | | S |
| Brake light | 59 | 1 | | | | S |

### 0x107 (263) — `Motor_04`

| Signal | Start | Len | Factor | Offset | Unit | Src |
|---|---|---|---|---|---|---|
| Oil pressure | 16 | 8 | 0.04 | 0 | bar | K |
| Engine speed (display) | 24 | 12 | 3 | 0 | rpm | K |
| Boost / manifold pressure | 39 | 9 | 0.01 | 0 | bar | K |

### 0x114 (276) — `Motor_10`

| Signal | Start | Len | Factor | Offset | Unit | Src |
|---|---|---|---|---|---|---|
| Manifold vacuum | 25 | 6 | 18 | 0 | mbar | S |
| Brake booster vacuum | 32 | 8 | 4 | 0 | mbar | S |

### 0x308 (776) — `ESP_04`

| Signal | Start | Len | Factor | Offset | Unit | Src |
|---|---|---|---|---|---|---|
| PSM lamp | 4 | 1 | | | | S |
| ABS lamp | 5 | 1 | | | | S |
| PSM off lamp | 15 | 1 | | | | S |
| ASR lamp | 31 | 1 | | | | S |

### 0x30B (779) — `Kombi_01`

| Signal | Start | Len | Factor | Offset | Unit | Src |
|---|---|---|---|---|---|---|
| Displayed speed | 48 | 10 | 0.32 | 0 | km/h | K |

### 0x640 (1600) — `Motor_07` (temperatures)

| Signal | Start | Len | Factor | Offset | Unit | Src |
|---|---|---|---|---|---|---|
| Intake temp quality flag | 0 | 1 | | | | S |
| Oil temp quality flag | 1 | 1 | | | | S |
| Coolant temp quality flag | 2 | 1 | | | | S |
| Intake air temperature | 8 | 8 | 0.75 | −48 | °C | K S |
| Oil temperature | 16 | 8 | 1 | −60 | °C | K S |
| Coolant temperature | 24 | 8 | 0.75 | −48 | °C | K S |

K uses factor 1, offset −75 for coolant.

### 0x6B2 (1714) — `Diagnose_01` (odometer and clock)

| Signal | Start | Len | Factor | Offset | Unit | Src |
|---|---|---|---|---|---|---|
| Odometer | 8 | 20 | 1 | 0 | km | K S |
| Year | 28 | 7 | 1 | 2000 | | K S |
| Month | 35 | 4 | 1 | 0 | | K S |
| Day | 39 | 5 | 1 | 0 | | K S |
| Hour | 44 | 5 | 1 | 0 | | K S |
| Minute | 49 | 6 | 1 | 0 | | K S |
| Second | 55 | 6 | 1 | 0 | | K S |

### 0x6B7 (1719) — `Kombi_02` (fuel and ambient)

| Signal | Start | Len | Factor | Offset | Unit | Src |
|---|---|---|---|---|---|---|
| Fuel level | 40 | 7 | 1 | 0 | L | K S |
| Outside temperature | 56 | 8 | 0.5 | −50 | °C | K S |

## RaceChrono equations

As published by K, with units converted to what RaceChrono expects (m/s for
speed, kPa for pressure). The PID is the decimal CAN ID.

| Channel | PID | Equation |
|---|---|---|
| Steering angle | 134 | `bitsToUintLe(raw,16,13)*0.1` |
| Wheel speed FL | 259 | `(bitsToUintLe(raw,16,12)*0.103)/3.6` |
| Wheel speed FR | 259 | `(bitsToUintLe(raw,28,12)*0.103)/3.6` |
| Wheel speed RL | 259 | `(bitsToUintLe(raw,40,12)*0.103)/3.6` |
| Wheel speed RR | 259 | `(bitsToUintLe(raw,52,12)*0.103)/3.6` |
| Clutch position | 260 | `(bitsToUintLe(raw,32,8)*0.4)-10` |
| Engine RPM | 261 | `bitsToUintLe(raw,16,16)*0.25` |
| Throttle position | 261 | `bitsToUintLe(raw,48,8)*0.4` |
| Brake pressure | 262 | `(bitsToUintLe(raw,16,10)*0.3-30)*100` |
| Oil pressure | 263 | `(bitsToUintLe(raw,16,8)*0.04)*100` |
| Manifold pressure | 263 | `(bitsToUintLe(raw,39,9)*0.01)*100` |
| Speed | 779 | `(bitsToUintLe(raw,48,10)*0.32)/3.6` |
| Engine oil temp | 1600 | `bitsToUintLe(raw,16,8)-60` |
| Coolant temp | 1600 | `bitsToUintLe(raw,24,8)-75` |
| Intake temp | 1600 | `(bitsToUintLe(raw,8,8)*0.75)-48` |
| Fuel level | 1719 | `bitsToUintLe(raw,40,7)` |
| Ambient temp | 1719 | `(bitsToUintLe(raw,56,8)*0.5)-50` |
| Gear, manual | 129 | `bitsToUintLe(raw,49,4)` |
| Gear, PDK | 258 | `bitsToUInt(raw,28,4)` |

Alternatives from other owners:

| Channel | PID | Equation |
|---|---|---|
| Steering angle, signed | 134 | `if(bitsToUintLe(raw,29,1),1,-1) * bitsToUintLe(raw,16,13) * 0.1` |
| Coolant temp | 1600 | `bitsToUIntLe(raw,24,8)*0.75-48` |

## Reading with an OBDLink adapter

Monitoring the whole bus overflows the adapter's buffer over Bluetooth. Pass
only the IDs you want:

```
ATSP6
ATS0
ATH1
ATCAF0
STFCP
STFAP 086,7FF
STFAP 103,7FF
STFAP 105,7FF
STFAP 106,7FF
STM
```

`STFAP <id>,<mask>` adds a pass filter; a mask of `7FF` matches one exact ID.
`STFCP` clears the pass filters.

K fed the tapped bus into an OBD2 splitter so that an OBDLink LX could log it
to RaceChrono Pro over Bluetooth.

## Differences between sources

| Signal | K | S |
|---|---|---|
| Wheel speed factor | 0.103 | 0.1 |
| Coolant temperature | raw − 75 | raw × 0.75 − 48 |
| Steering angle | unsigned | magnitude plus sign bit at 29 |
| Longitudinal acceleration | 0.03125, −16 (m/s²) | 0.0031866, −1.6315 (g) — the same scaling in different units |
| `0x102` bits 28–31 | PDK gear (4 bits) | PDK start/stop (2 bits); gear is at bit 24 |
| Brake pressure | First published as 8 bits, factor 1, offset −99; later replaced by the 10-bit version above | 10 bits, 0.3, −30 |

## Not available

- **Tyre pressure and temperature** are not on the Drive or Chassis bus. A
  reader of K reports them on the MMI bus at `0x673` (1651): bytes 0–3
  pressure FL, FR, RL, RR in 0.1 bar steps, bytes 4–7 temperature
  (raw − 60 °C). Unverified.
- **Ride height and damper currents** are not broadcast; they are read from
  the PASM control unit by diagnostic request.
- **Real accelerator pedal position**, as opposed to the throttle value on
  `0x105`, has not been identified.

## Sources

- **K** — [Porsche 718 Cayman CAN BUS Track Day Data](https://planetkris.com/porsche-718-cayman-can-bus-track-day-data/) and [Unlocking the Porsche 718 CAN bus](https://planetkris.com/unlocking-the-porsche-718-can-bus/), planetkris.com.
- **S** — [718 CAN Chassis Bus Decoding](https://rennlist.com/forums/718-forum/1520978-718-can-chassis-bus-decoding.html), Rennlist.
- [CANBus telemetry in a GT4 via OBD](https://rennlist.com/forums/gt4-spyder/1488348-canbus-telemetry-in-a-gt4-via-obd.html), Rennlist — signed steering and coolant corrections.
- [Successfully hacked my 718 GTS CAN Bus for RaceChrono Data](https://www.718forum.com/threads/successfully-hacked-my-718-gts-can-bus-for-racechrono-data.31918/), 718forum — the original thread by K's author. Posts there by other members are not included in this file.
- Message names follow the VW group convention; K used [opendbc's `vw_mqb_2010.dbc`](https://github.com/commaai/opendbc/blob/master/opendbc/dbc/vw_mqb_2010.dbc) as a naming reference.

## Disclaimer

Tapping a vehicle CAN bus is at your own risk. Listen only; do not transmit
on a bus tap.
