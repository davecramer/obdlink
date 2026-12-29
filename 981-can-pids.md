# Porsche 981 CAN IDs and PASM diagnostic identifiers

CAN message IDs for the Porsche 981 (Boxster / Cayman, 2013–2016), plus the
diagnostic identifiers for reading live values from the PASM (suspension)
control unit.

> **Status: unverified on the author's car.** Each entry is marked with where
> it came from and whether anyone has confirmed it on a 981. Treat everything
> as a starting point and check it against a known reading before relying on it.

See also: [718 (982) CAN IDs](718-can-pids.md).

## Contents

- [Buses and wiring](#buses-and-wiring)
- [Broadcast messages](#broadcast-messages)
- [PASM diagnostic identifiers](#pasm-diagnostic-identifiers)
- [Reading with an OBDLink MX+](#reading-with-an-obdlink-mx)
- [Open questions](#open-questions)
- [Sources](#sources)

## Buses and wiring

The gateway joins six CAN buses. CAN Low is orange/brown on every one of them,
so identify a pair by its High wire. Colours are from the 2013 wiring diagram.

| Bus | High | Low | Gateway pins (High / Low) |
|---|---|---|---|
| Comfort | orange/green | orange/brown | A15 / A5 |
| Drive | orange/black | orange/brown | A16 / A6 |
| Crash | orange/blue | orange/brown | A17 / A7 |
| MMI | orange/violet | orange/brown | A18 / A8 |
| Diagnostics (OBD2 pins 6 / 14) | orange/black | orange/brown | A19 / A9 |
| **Chassis** | **orange/red** | **orange/brown** | **A20 / A10** |

The OBD2 port only carries the Diagnostics bus. It does not show broadcast
traffic; it answers diagnostic requests. The broadcast messages below were
read from a direct tap on the **Chassis** pair (orange/red, orange/brown).

Bus speed is assumed to be 500 kbit/s.

## Broadcast messages

All messages are 8 bytes. All signals are unsigned, Intel (little-endian) bit
order. `Start` and `Len` are the DBC start bit and bit length.

```
value = raw * factor + offset
RaceChrono: bitsToUintLe(raw, start, len) * factor + offset
```

**981 column:** ✅ confirmed on a 981 by another owner · ❌ reported not
working on a 981 · ❔ untested on a 981 (seen on the 718 only).

### 0x086 — steering (`LWI_01`, 10 ms)

| Signal | Start | Len | Factor | Offset | Unit | 981 |
|---|---|---|---|---|---|---|
| Steering angle (magnitude) | 16 | 13 | 0.1 | 0 | deg | ✅ |
| Steering angle sign | 29 | 1 | | | | ✅ |
| Steering rate sign | 30 | 1 | | | | ❔ |
| Steering rate | 31 | 9 | 5 | 0 | deg/s | ❔ |

Signed angle in RaceChrono:

```
if(bitsToUintLe(raw,29,1),1,-1) * bitsToUintLe(raw,16,13) * 0.1
```

### 0x100 — vehicle speed and stability flags (`ESP_01`, 20 ms)

| Signal | Start | Len | Factor | Offset | Unit | 981 |
|---|---|---|---|---|---|---|
| Vehicle speed | 32 | 16 | 0.01 | 0 | km/h | ❔ |
| ABS active | 56 | 1 | | | | ❔ |
| ASR active | 57 | 1 | | | | ❔ |
| PSM active | 61 | 1 | | | | ❔ |

### 0x101 — accelerations and yaw (`ESP_02`, 20 ms)

| Signal | Start | Len | Factor | Offset | Unit | 981 |
|---|---|---|---|---|---|---|
| Stationary | 15 | 1 | | | | ❔ |
| Lateral acceleration | 16 | 8 | 0.01 | −1.27 | g | ❔ |
| Longitudinal acceleration | 24 | 10 | 0.03125 | −16 | m/s² | ❔ |
| Yaw rate (magnitude) | 40 | 14 | 0.01 | 0 | deg/s | ❔ |
| Yaw rate sign | 54 | 1 | | | | ❔ |

### 0x103 — wheel speeds (`ESP_03`)

| Signal | Start | Len | Factor | Offset | Unit | 981 |
|---|---|---|---|---|---|---|
| Wheel speed front left | 16 | 12 | 0.1 | 0 | km/h | ✅ |
| Wheel speed front right | 28 | 12 | 0.1 | 0 | km/h | ✅ |
| Wheel speed rear left | 40 | 12 | 0.1 | 0 | km/h | ✅ |
| Wheel speed rear right | 52 | 12 | 0.1 | 0 | km/h | ✅ |

One source uses a factor of 0.103 instead of 0.1.

### 0x104 — clutch and parking brake (`EPB_01`)

| Signal | Start | Len | Factor | Offset | Unit | 981 |
|---|---|---|---|---|---|---|
| Clutch pedal | 32 | 8 | 0.5 | −12.5 | % | ✅ |
| Parking brake switch | 52 | 2 | | | | ❔ |
| Parking brake status | 61 | 2 | | | | ❔ |

The 718 scaling for the clutch is factor 0.4, offset −10.

### 0x105 — engine (`Motor_03`, 10 ms)

| Signal | Start | Len | Factor | Offset | Unit | 981 |
|---|---|---|---|---|---|---|
| Engine speed | 16 | 16 | 0.25 | 0 | rpm | ✅ |
| Brake switch 1 | 34 | 1 | | | | ❔ |
| Brake switch 2 | 35 | 1 | | | | ❔ |
| Engine running | 39 | 1 | | | | ❔ |
| Idle target speed | 40 | 8 | 10 | 0 | rpm | ❔ |
| Throttle / pedal position | 48 | 8 | 0.4 | 0 | % | ✅ |

### 0x106 — brakes (`ESP_05`)

| Signal | Start | Len | Factor | Offset | Unit | 981 |
|---|---|---|---|---|---|---|
| Brake pressure | 16 | 10 | 0.3 | −30 | bar | ✅ |
| Driver braking | 26 | 1 | | | | ❔ |
| Reverse detected | 39 | 1 | | | | ❔ |
| Brake light | 59 | 1 | | | | ❔ |

### 0x640 — temperatures (`Motor_07`)

| Signal | Start | Len | Factor | Offset | Unit | 981 |
|---|---|---|---|---|---|---|
| Intake air temperature | 8 | 8 | 0.75 | −48 | °C | ✅ |
| Oil temperature | 16 | 8 | 1 | −60 | °C | ✅ |
| Coolant temperature | 24 | 8 | 0.75 | −48 | °C | ✅ |

### 0x6B2 — odometer and clock (`Diagnose_01`, 1000 ms)

| Signal | Start | Len | Factor | Offset | Unit | 981 |
|---|---|---|---|---|---|---|
| Odometer | 8 | 20 | 1 | 0 | km | ❔ |
| Year | 28 | 7 | 1 | 2000 | | ❔ |
| Month | 35 | 4 | 1 | 0 | | ❔ |
| Day | 39 | 5 | 1 | 0 | | ❔ |
| Hour | 44 | 5 | 1 | 0 | | ❔ |
| Minute | 49 | 6 | 1 | 0 | | ❔ |
| Second | 55 | 6 | 1 | 0 | | ❔ |

### 0x6B7 — fuel and ambient (`Kombi_02`)

| Signal | Start | Len | Factor | Offset | Unit | 981 |
|---|---|---|---|---|---|---|
| Fuel level | 40 | 7 | 1 | 0 | L | ✅ |
| Outside temperature | 56 | 8 | 0.5 | −50 | °C | ✅ |

### Other messages seen on the 718

Untested on a 981 unless marked.

| ID | Name | Signal | Start | Len | Factor | Offset | Unit | 981 |
|---|---|---|---|---|---|---|---|---|
| 0x080 | `Motor_01` | Driver torque request (raw) | 52 | 10 | 1 | 0 | | ❔ |
| 0x080 | `Motor_01` | Kickdown | 62 | 1 | | | | ❔ |
| 0x081 | `Motor_02` | Target torque (raw) | 22 | 10 | 1 | 0 | | ❔ |
| 0x081 | `Motor_02` | Actual torque (raw) | 32 | 10 | 1 | 0 | | ❔ |
| 0x081 | `Motor_02` | Gear, manual (0 stopped, 1–6, 13 reverse, 14 none) | 49 | 4 | 1 | 0 | | ❌ |
| 0x082 | `Getriebe_01` | Shift active | 12 | 1 | | | | ❔ |
| 0x082 | `Getriebe_01` | PDK clutch state | 13 | 2 | | | | ❔ |
| 0x102 | `Getriebe_03` | Gear | 24 | 4 | 1 | 0 | | ❔ |
| 0x102 | `Getriebe_03` | PDK input shaft speed | 48 | 14 | 1 | 0 | rpm | ❔ |
| 0x107 | `Motor_04` | Oil pressure | 16 | 8 | 0.04 | 0 | bar | ❌ |
| 0x107 | `Motor_04` | Boost / manifold pressure | 39 | 9 | 0.01 | 0 | bar | ❔ |
| 0x114 | `Motor_10` | Manifold vacuum | 25 | 6 | 18 | 0 | mbar | ❔ |
| 0x114 | `Motor_10` | Brake booster vacuum | 32 | 8 | 4 | 0 | mbar | ❔ |
| 0x308 | `ESP_04` | PSM / ABS / PSM-off / ASR lamps | 4, 5, 15, 31 | 1 | | | | ❔ |
| 0x30B | `Kombi_01` | Displayed speed | 48 | 10 | 0.32 | 0 | km/h | ❌ |

Tyre pressure is reported to be on the MMI bus, not Chassis: `0x673`
(`RDK_04`), bytes 0–3 pressure FL, FR, RL, RR in 0.1 bar steps, bytes 4–7
temperature (raw − 60 °C). Unverified.

### IDs known by name only

The factory diagnostic data names these messages for the 981/991 platform but
gives no bit layout. Some share an ID with a message above; see
[Open questions](#open-questions).

| ID | Name | Content |
|---|---|---|
| 0x081 | `Bremse_05` | Longitudinal acceleration, raw and offset |
| 0x087 | `Motor_02` | Engine / gearbox codes |
| 0x105 | `Bremse_02` | |
| 0x106 | `Bremse_06` | Standstill, hold, parking-brake request |
| 0x108 | `Bremse_03` | Brake pressure |
| 0x108 | `Fahrwerk_01_FR` | Ride heights, "heights calibrated" flag |
| 0x10A | `Getriebe_01` | Gear, shift active |
| 0x116 | `ESP_10` | Wheel pulse counters and direction |
| 0x117 | `Bremse_04` | |
| 0x186 | `Bremse_01` | Vehicle speed, brake light |
| 0x30A | `GW_Fwk_02` | Gateway to chassis: rpm, pedal, engine running |
| 0x38A | `GW_Fwk_01` | Gateway to chassis: doors, belt, reverse light |

## PASM diagnostic identifiers

These are not broadcast. The PASM control unit returns them when asked, using
UDS service `0x22` (ReadDataByIdentifier) over ISO-TP.

| | |
|---|---|
| Request ID | `0x755` |
| Response ID | `0x7BF` |
| Request | `22 <id high> <id low>` |
| Response | `62 <id high> <id low> <data…>` |

Byte numbers below count from the first data byte, i.e. the fourth byte of the
response. Multi-byte values are assumed to be high byte first; this has not
been confirmed. `s16` is signed 16-bit, `u16` unsigned 16-bit, `u8` unsigned
8-bit.

The four height sensors are wired directly to the PASM unit (supply, signal
and ground each), so this is the only way to read them over CAN.

### 0x0000 — ride heights

| Byte | Value | Type | Scaling | Unit |
|---|---|---|---|---|
| 0 | Height sensor supply voltage | u8 | × 0.1 | V |
| 1 | Raw sensor signal, front left | u8 | × 1 | % PWM |
| 2 | Raw sensor signal, front right | u8 | × 1 | % PWM |
| 3 | Raw sensor signal, rear left | u8 | × 1 | % PWM |
| 4 | Raw sensor signal, rear right | u8 | × 1 | % PWM |
| 5–6 | Height front left | s16 | × 0.01 | mm |
| 7–8 | Height front right | s16 | × 0.01 | mm |
| 9–10 | Height rear left | s16 | × 0.01 | mm |
| 11–12 | Height rear right | s16 | × 0.01 | mm |
| 13 | Calibration status (0 not calibrated, 1 calibrated, 2 reset) | u8 | | |
| 14–15 | Correction value front left | s16 | × 0.01 | mm |
| 16–17 | Correction value front right | s16 | × 0.01 | mm |
| 18–19 | Correction value rear left | s16 | × 0.01 | mm |
| 20–21 | Correction value rear right | s16 | × 0.01 | mm |

The reply is 25 bytes, so it arrives as a multi-frame ISO-TP message.

### 0x0005 — damper currents

| Byte | Value | Type | Scaling | Unit |
|---|---|---|---|---|
| 0–1 | Damper current front left | u16 | × 0.001 | A |
| 2–3 | Damper current front right | u16 | × 0.001 | A |
| 4–5 | Damper current rear left | u16 | × 0.001 | A |
| 6–7 | Damper current rear right | u16 | × 0.001 | A |

### 0x0006 — vehicle

| Byte | Value | Type | Scaling | Unit |
|---|---|---|---|---|
| 0 | Battery voltage | u8 | × 0.1 | V |
| 1–2 | Vehicle speed | u16 | | km/h |
| 3–4 | Engine speed | u16 | | rpm |
| 5 | Ignition | u8 | | |
| 6 | Starter | u8 | | |
| 7–8 | Vehicle acceleration | s16 | × 0.1 | m/s² |

### 0x0007 — damper control

| Byte | Value | Type | Scaling | Unit |
|---|---|---|---|---|
| 0 | Limp-home status | u8 | | |
| 1–8 | Damper currents FL, FR, RL, RR | u16 × 4 | × 0.001 | A |
| 9–10 | Body acceleration front left | s16 | × 0.1 | m/s² |
| 11–12 | Body acceleration front right | s16 | × 0.1 | m/s² |
| 13–14 | Body acceleration rear | s16 | × 0.1 | m/s² |
| 15 | Parameter set index | u8 | | |
| 16 | Version | u8 | | |
| 17 | PASM mode (1 Comfort, 2 Normal, 3 Sport, 7 fault) | u8 | | |

### 0x0008 — level sensor calibration status

| Byte | Value | Type | Scaling | Unit |
|---|---|---|---|---|
| 0 | Calibration process (1 active, 2 successful, 3 not successful) | u8 | | |
| 1 | Calibration attempt counter | u8 | | |
| 2 | Front level sensor status | u8 | | |
| 3 | Rear level sensor status | u8 | | |
| 4–5 | Height front left | s16 | × 0.01 | mm |
| 6–7 | Height front right | s16 | × 0.01 | mm |
| 8–9 | Height rear left | s16 | × 0.01 | mm |
| 10–11 | Height rear right | s16 | × 0.01 | mm |

### Single-value identifiers

| Identifier | Value | Scaling | Unit |
|---|---|---|---|
| 0x0010 | Driving situation (see below) | | |
| 0x0011 | Coolant temperature | raw × 0.75 − 48 | °C |
| 0x0015 | Body acceleration front left | | |
| 0x0016 | Body acceleration front right | | |
| 0x0017 | Body acceleration rear | | |
| 0x0035 | Lateral acceleration (from CAN) | raw × 0.01 − 2.88 | g |
| 0x003F | Longitudinal acceleration (from CAN) | raw × 0.03125 − 20.03 | m/s² |

Driving situation values: 0 not detected · 1 smooth road, normal · 2 smooth
road, sport · 3 rough road, high frequency · 4 rough road, low frequency ·
5 tip in · 6 tip out · 7 power hopping · 8 race circuit · 9 not available.

Standard identification identifiers also answer: `0xF190` VIN, `0xF187` part
number.

The PASM unit also supports routines (service `0x31`) that calibrate the level
sensors and drive the damper valves. They change the car's state and are
deliberately not listed here.

## Reading with an OBDLink MX+

### PASM values, through the OBD2 port

```
ATZ
ATE0
ATSP6
ATSH 755
ATCRA 7BF
ATFCSH 755
ATFCSD 30 00 00
ATFCSM 1
22 00 00
```

### Broadcast messages, from a Chassis bus tap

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
`STFCP` clears the pass filters. To survey a range, loosen the mask, e.g.
`STFAP 100,700` passes `0x100`–`0x1FF`.

## Open questions

- **Byte order of the PASM values** is assumed, not decoded.
- **PASM identifiers `0x0000`–`0x003F`** are an unusually low range. That is
  what the diagnostic data stores, but the data is shared with the 991, so
  some identifiers may be rejected by a 981.
- **`0x108`** is named both as a brake-pressure message and as a ride-height
  message (`Fahrwerk_01_FR`). If it carries ride height on the 981, PASM
  heights could be read without polling. Watching whether its bytes follow a
  corner being pushed down or the brake pedal would settle it.
- **`0x081`, `0x105`, `0x106`** each have two different names in the factory
  data (an engine/ESP name and a brake name). They may belong to different
  model generations.
- **Wheel speed factor** is 0.1 in one source and 0.103 in another.

## Sources

- [Porsche 718 Cayman CAN BUS Track Day Data](https://planetkris.com/porsche-718-cayman-can-bus-track-day-data/) and [Unlocking the Porsche 718 CAN bus](https://planetkris.com/unlocking-the-porsche-718-can-bus/) — 718 Drive bus definitions.
- [718 CAN Chassis Bus Decoding](https://rennlist.com/forums/718-forum/1520978-718-can-chassis-bus-decoding.html) — 718 Chassis bus definitions.
- [CANBus telemetry in a GT4 via OBD](https://rennlist.com/forums/gt4-spyder/1488348-canbus-telemetry-in-a-gt4-via-obd.html) — the 981 confirmations and corrections.
- Porsche factory wiring diagrams and diagnostic data for the 981 — wire colours, message names and IDs, and the PASM identifiers.

## Disclaimer

Tapping a vehicle CAN bus and sending diagnostic requests is at your own risk.
Listen-only monitoring is the safe default; do not transmit on a bus tap.
