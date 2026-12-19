package com.ccplay.controller

import android.annotation.SuppressLint
import android.os.Bundle
import android.view.MotionEvent
import android.view.View
import android.view.animation.AccelerateDecelerateInterpolator
import android.widget.ArrayAdapter
import android.widget.Toast
import androidx.appcompat.app.AppCompatActivity
import com.ccplay.controller.databinding.ActivityMainBinding
import java.util.concurrent.Executors
import java.util.concurrent.ScheduledFuture
import java.util.concurrent.TimeUnit

class MainActivity : AppCompatActivity() {

    private lateinit var binding: ActivityMainBinding
    private val state = ControllerState()
    private val sender = NetworkSender()
    private val scheduler = Executors.newSingleThreadScheduledExecutor()
    private var sendTask: ScheduledFuture<*>? = null
    private var connected = false

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        binding = ActivityMainBinding.inflate(layoutInflater)
        setContentView(binding.root)
        window.addFlags(android.view.WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON)

        binding.modeSpinner.adapter = ArrayAdapter(this, android.R.layout.simple_spinner_dropdown_item,
            listOf("WiFi (UDP)", "USB (TCP/Network)", "Bluetooth"))

        setupButtons()
        setupJoysticks()
        setupConnection()
        setupProfiles()
        introAnimation()
    }

    private fun introAnimation() {
        binding.statusText.alpha = 0f
        binding.statusText.animate().alpha(1f).setDuration(600).start()
        binding.leftStick.scaleX = 0.9f; binding.leftStick.scaleY = 0.9f
        binding.rightStick.scaleX = 0.9f; binding.rightStick.scaleY = 0.9f
        binding.leftStick.animate().scaleX(1f).scaleY(1f).setDuration(500).setInterpolator(AccelerateDecelerateInterpolator()).start()
        binding.rightStick.animate().scaleX(1f).scaleY(1f).setDuration(500).setStartDelay(80).setInterpolator(AccelerateDecelerateInterpolator()).start()
    }

    private fun pressAnim(v: View, pressed: Boolean) {
        val scale = if (pressed) 0.92f else 1f
        v.animate().scaleX(scale).scaleY(scale).setDuration(70).start()
    }

    @SuppressLint("ClickableViewAccessibility")
    private fun setupButtons() {
        fun bind(btn: View, name: String) {
            btn.setOnTouchListener { v, e ->
                when (e.actionMasked) {
                    MotionEvent.ACTION_DOWN -> { state.setButton(name, true); v.isPressed = true; pressAnim(v, true) }
                    MotionEvent.ACTION_UP, MotionEvent.ACTION_CANCEL -> { state.setButton(name, false); v.isPressed = false; pressAnim(v, false) }
                }
                true
            }
        }
        bind(binding.btnA, "A"); bind(binding.btnB, "B"); bind(binding.btnX, "X"); bind(binding.btnY, "Y")
        bind(binding.btnUp, "UP"); bind(binding.btnDown, "DOWN"); bind(binding.btnLeft, "LEFT"); bind(binding.btnRight, "RIGHT")
        bind(binding.btnLB, "LB"); bind(binding.btnRB, "RB")
        bind(binding.btnStart, "START"); bind(binding.btnBack, "BACK"); bind(binding.btnGuide, "GUIDE")
        bindTrigger(binding.btnLT, "LT")
        bindTrigger(binding.btnRT, "RT")
    }

    @SuppressLint("ClickableViewAccessibility")
    private fun bindTrigger(btn: View, name: String) {
        btn.setOnTouchListener { v, e ->
            when (e.actionMasked) {
                MotionEvent.ACTION_DOWN -> { if (name == "LT") state.lt = 1.0 else state.rt = 1.0; v.isPressed = true; pressAnim(v,true) }
                MotionEvent.ACTION_UP, MotionEvent.ACTION_CANCEL -> { if (name == "LT") state.lt = 0.0 else state.rt = 0.0; v.isPressed = false; pressAnim(v,false) }
            }
            true
        }
    }

    private fun setupJoysticks() {
        binding.leftStick.onMove = { x, y -> state.lx = x.toDouble(); state.ly = y.toDouble() }
        binding.rightStick.onMove = { x, y -> state.rx = x.toDouble(); state.ry = y.toDouble() }
    }

    private fun pulseStatus() {
        binding.statusText.animate().scaleX(1.06f).scaleY(1.06f).setDuration(180).withEndAction {
            binding.statusText.animate().scaleX(1f).scaleY(1f).setDuration(180).start()
        }.start()
    }

    private fun setupConnection() {
        sender.onLog = { msg -> runOnUiThread { binding.statusText.text = msg; pulseStatus() } }
        binding.connectBtn.setOnClickListener {
            val mode = when (binding.modeSpinner.selectedItemPosition) {
                1 -> NetworkSender.Mode.USB
                2 -> NetworkSender.Mode.BLUETOOTH
                else -> NetworkSender.Mode.WIFI
            }
            val host = binding.ipInput.text.toString().trim()
            val port = binding.portInput.text.toString().trim().toIntOrNull() ?: 50505
            if (host.isEmpty()) { toast("Enter PC IP (or Bluetooth MAC for BT mode)"); return@setOnClickListener }
            state.profile = binding.profileInput.text.toString().trim().ifEmpty { "Default" }
            try {
                sender.connect(mode, host, port)
                connected = true
                binding.statusText.text = "Connected ($mode)"
                binding.statusText.setTextColor(0xFF7EF0A8.toInt())
                pulseStatus()
                startSending()
                toast("Connected")
            } catch (e: Exception) {
                connected = false
                binding.statusText.text = "Connect failed"
                binding.statusText.setTextColor(0xFFFF9A9A.toInt())
                toast("Connect failed: ${e.message}")
            }
        }

        binding.disconnectBtn.setOnClickListener {
            stopSending()
            sender.close()
            connected = false
            binding.statusText.text = "Disconnected"
            binding.statusText.setTextColor(0xFFA8B8B1.toInt())
            pulseStatus()
            toast("Disconnected")
        }
    }

    private fun setupProfiles() {
        val prefs = getSharedPreferences("ccplay_profiles", MODE_PRIVATE)
        binding.saveProfileBtn.setOnClickListener {
            val name = binding.profileInput.text.toString().trim().ifEmpty { "Default" }
            prefs.edit().putString("profile_$name", name).putString("last_profile", name).apply()
            val names = prefs.getStringSet("profile_names", mutableSetOf())?.toMutableSet() ?: mutableSetOf()
            names.add(name)
            prefs.edit().putStringSet("profile_names", names).apply()
            pulseStatus()
            toast("Saved profile: $name")
        }
        binding.loadProfileBtn.setOnClickListener {
            val names = prefs.getStringSet("profile_names", emptySet())?.sorted() ?: emptyList()
            if (names.isEmpty()) { toast("No saved profiles"); return@setOnClickListener }
            val current = binding.profileInput.text.toString().trim()
            val idx = names.indexOf(current)
            val next = names[(idx + 1) % names.size]
            binding.profileInput.setText(next)
            state.profile = next
            prefs.edit().putString("last_profile", next).apply()
            pulseStatus()
            toast("Loaded profile: $next")
        }

        val last = prefs.getString("last_profile", "Default") ?: "Default"
        binding.profileInput.setText(last)
        state.profile = last
    }

    private fun startSending() {
        stopSending()
        sendTask = scheduler.scheduleAtFixedRate({
            if (connected) {
                state.profile = binding.profileInput.text.toString().trim().ifEmpty { "Default" }
                sender.sendInput(state)
            }
        }, 0, 16, TimeUnit.MILLISECONDS)
    }

    private fun stopSending() {
        sendTask?.cancel(false)
        sendTask = null
    }

    private fun toast(msg: String) = Toast.makeText(this, msg, Toast.LENGTH_SHORT).show()

    override fun onDestroy() {
        stopSending()
        sender.close()
        scheduler.shutdownNow()
        super.onDestroy()
    }
}
