package com.ccplay.controller

class ControllerState {
    var seq: Long = 0
    var profile: String = "Default"
    val buttons: MutableMap<String, Int> = mutableMapOf(
        "A" to 0, "B" to 0, "X" to 0, "Y" to 0,
        "UP" to 0, "DOWN" to 0, "LEFT" to 0, "RIGHT" to 0,
        "LB" to 0, "RB" to 0, "LS" to 0, "RS" to 0,
        "START" to 0, "BACK" to 0, "GUIDE" to 0
    )
    @Volatile var lx: Double = 0.0
    @Volatile var ly: Double = 0.0
    @Volatile var rx: Double = 0.0
    @Volatile var ry: Double = 0.0
    @Volatile var lt: Double = 0.0
    @Volatile var rt: Double = 0.0

    fun setButton(name: String, pressed: Boolean) { buttons[name] = if (pressed) 1 else 0 }
}
