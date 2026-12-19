package com.ccplay.controller

import android.content.Context
import android.graphics.Canvas
import android.graphics.Color
import android.graphics.Paint
import android.util.AttributeSet
import android.view.MotionEvent
import android.view.View
import kotlin.math.atan2
import kotlin.math.cos
import kotlin.math.hypot
import kotlin.math.min
import kotlin.math.sin

class JoystickView @JvmOverloads constructor(
    context: Context, attrs: AttributeSet? = null
) : View(context, attrs) {

    var onMove: ((x: Float, y: Float) -> Unit)? = null

    private val basePaint = Paint(Paint.ANTI_ALIAS_FLAG).apply { color = Color.parseColor("#22312C"); style = Paint.Style.FILL }
    private val ringPaint = Paint(Paint.ANTI_ALIAS_FLAG).apply { color = Color.parseColor("#3ECF94"); style = Paint.Style.STROKE; strokeWidth = 4f }
    private val knobPaint = Paint(Paint.ANTI_ALIAS_FLAG).apply { color = Color.parseColor("#3ECF94"); style = Paint.Style.FILL }
    private val textPaint = Paint(Paint.ANTI_ALIAS_FLAG).apply { color = Color.parseColor("#A8B8B1"); textSize = 28f; textAlign = Paint.Align.CENTER }

    private var knobX = 0f
    private var knobY = 0f
    private var radius = 0f
    private var knobRadius = 0f
    private var active = false

    override fun onSizeChanged(w: Int, h: Int, oldw: Int, oldh: Int) {
        radius = min(w, h) * 0.38f
        knobRadius = min(w, h) * 0.12f
        knobX = w / 2f
        knobY = h / 2f
    }

    override fun onDraw(canvas: Canvas) {
        val cx = width / 2f
        val cy = height / 2f
        canvas.drawCircle(cx, cy, radius, basePaint)
        canvas.drawCircle(cx, cy, radius, ringPaint)
        canvas.drawCircle(cx, cy, 8f, knobPaint)
        val kx = if (active) knobX else cx
        val ky = if (active) knobY else cy
        canvas.drawCircle(kx, ky, knobRadius, knobPaint)
        if (!active) canvas.drawText("STICK", cx, cy + radius + 28f, textPaint)
    }

    override fun onTouchEvent(event: MotionEvent): Boolean {
        val cx = width / 2f
        val cy = height / 2f
        when (event.actionMasked) {
            MotionEvent.ACTION_DOWN, MotionEvent.ACTION_MOVE, MotionEvent.ACTION_POINTER_DOWN -> {
                val dx = event.x - cx
                val dy = event.y - cy
                val dist = hypot(dx, dy)
                val clamped = min(dist, radius)
                val angle = atan2(dy, dx)
                knobX = cx + cos(angle) * clamped
                knobY = cy + sin(angle) * clamped
                active = true
                val nx = (knobX - cx) / radius
                val ny = (knobY - cy) / radius
                onMove?.invoke(nx.coerceIn(-1f, 1f), ny.coerceIn(-1f, 1f))
                invalidate()
            }
            MotionEvent.ACTION_UP, MotionEvent.ACTION_CANCEL, MotionEvent.ACTION_POINTER_UP -> {
                active = false
                knobX = cx; knobY = cy
                onMove?.invoke(0f, 0f)
                invalidate()
            }
        }
        return true
    }
}
