package com.ccplay.controller

import android.bluetooth.BluetoothAdapter
import android.bluetooth.BluetoothSocket
import android.util.Log
import org.json.JSONObject
import java.io.OutputStream
import java.net.DatagramPacket
import java.net.DatagramSocket
import java.net.InetAddress
import java.util.UUID
import java.util.concurrent.Executors

class NetworkSender {
    enum class Mode { WIFI, USB, BLUETOOTH }

    private val io = Executors.newSingleThreadExecutor()
    @Volatile private var udp: DatagramSocket? = null
    @Volatile private var address: InetAddress? = null
    @Volatile private var port: Int = 50505
    @Volatile private var mode: Mode = Mode.WIFI
    @Volatile private var btSocket: BluetoothSocket? = null
    @Volatile private var btOut: OutputStream? = null

    var onLog: ((String) -> Unit)? = null

    fun connect(mode: Mode, host: String, port: Int) {
        this.mode = mode
        this.port = port
        closeSockets()
        when (mode) {
            Mode.WIFI, Mode.USB -> {
                udp = DatagramSocket()
                address = InetAddress.getByName(host)
                sendJson(JSONObject().put("type", "hello").put("device", android.os.Build.MODEL).put("version", 1))
                onLog?.invoke("UDP ready to $host:$port")
            }
            Mode.BLUETOOTH -> {
                // host should be MAC address of paired PC
                val adapter = BluetoothAdapter.getDefaultAdapter() ?: throw IllegalStateException("Bluetooth not available")
                val device = try {
                    adapter.bondedDevices.firstOrNull { it.address.equals(host, true) || it.name.equals(host, true) }
                        ?: adapter.getRemoteDevice(host)
                } catch (e: Exception) { throw IllegalStateException("Bluetooth device not found. Enter paired PC MAC address.") }
                val uuid = UUID.fromString("00001101-0000-1000-8000-00805F9B34FB") // SPP
                val socket = device.createRfcommSocketToServiceRecord(uuid)
                adapter.cancelDiscovery()
                socket.connect()
                btSocket = socket
                btOut = socket.outputStream
                sendJson(JSONObject().put("type", "hello").put("device", android.os.Build.MODEL).put("version", 1))
                onLog?.invoke("Bluetooth connected to ${device.name ?: device.address}")
            }
        }
    }

    fun sendInput(state: ControllerState) {
        val json = JSONObject()
            .put("type", "input")
            .put("seq", state.seq++)
            .put("profile", state.profile)
            .put("buttons", JSONObject(state.buttons as Map<*, *>))
            .put("axes", JSONObject(mapOf("LX" to state.lx, "LY" to state.ly, "RX" to state.rx, "RY" to state.ry)))
            .put("triggers", JSONObject(mapOf("LT" to state.lt, "RT" to state.rt)))
        sendJson(json)
    }

    fun sendBye() {
        try { sendJson(JSONObject().put("type", "bye")) } catch (_: Exception) {}
    }

    private fun sendJson(obj: JSONObject) {
        val bytes = obj.toString().toByteArray(Charsets.UTF_8)
        io.execute {
            try {
                when (mode) {
                    Mode.WIFI, Mode.USB -> {
                        val a = address ?: return@execute
                        val s = udp ?: return@execute
                        s.send(DatagramPacket(bytes, bytes.size, a, port))
                    }
                    Mode.BLUETOOTH -> {
                        btOut?.write(bytes)
                        btOut?.write('\n'.code)
                        btOut?.flush()
                    }
                }
            } catch (e: Exception) {
                Log.w("CCPlay", "send failed", e)
            }
        }
    }

    fun close() {
        sendBye()
        io.execute { closeSockets() }
    }

    private fun closeSockets() {
        try { udp?.close() } catch (_: Exception) {}
        try { btOut?.close() } catch (_: Exception) {}
        try { btSocket?.close() } catch (_: Exception) {}
        udp = null; btOut = null; btSocket = null; address = null
    }
}
