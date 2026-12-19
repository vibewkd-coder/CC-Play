# CC-Play Input Protocol (v1)

Transport: UDP (WiFi/USB-network) default. Bluetooth uses same JSON messages over RFCOMM stream (newline-delimited).

## Messages

### Hello (Android -> PC)
```json
{ "type":"hello", "device":"Android Device", "version":1 }
```

### Ping / Pong
```json
{ "type":"ping", "t": 1710000000000 }
{ "type":"pong", "t": 1710000000000 }
```

### Input state (Android -> PC, sent frequently)
```json
{
  "type":"input",
  "seq": 12,
  "buttons": {
    "A":0,"B":0,"X":0,"Y":0,
    "UP":0,"DOWN":0,"LEFT":0,"RIGHT":0,
    "LB":0,"RB":0,
    "LS":0,"RS":0,
    "START":0,"BACK":0,"GUIDE":0
  },
  "axes": { "LX":0.0, "LY":0.0, "RX":0.0, "RY":0.0 },
  "triggers": { "LT":0.0, "RT":0.0 }
}
```

- Buttons: 0 or 1.
- Axes: -1.0 to 1.0 (LY/RY: -1 up, +1 down).
- Triggers: 0.0 to 1.0.

### Disconnect
```json
{ "type":"bye" }
```

## Notes
- PC applies deadzone.
- PC keeps last state; timeout clears buttons (safety).
- Layout/profile is handled on Android; PC receives normalized Xbox-style input.
