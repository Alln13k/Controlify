package com.controlify.app

import androidx.compose.foundation.Canvas
import androidx.compose.foundation.layout.*
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.ui.Modifier
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.unit.dp

@Composable
fun CpuHistory(samples: List<Double?>) {
    Text("CPU · 60 dernières mesures · échelle 0–100 %", color = Studio.Muted)
    Canvas(Modifier.fillMaxWidth().height(100.dp).padding(vertical = 12.dp)) {
        for (i in 0..4) {
            val y = size.height * i / 4f
            drawLine(Studio.Border, Offset(0f, y), Offset(size.width, y))
        }
        samples.zipWithNext().forEachIndexed { index, (a, b) ->
            if (a != null && b != null) drawLine(Studio.Accent,
                Offset(size.width * index / 59f, size.height * (1f - a.toFloat() / 100f)),
                Offset(size.width * (index + 1) / 59f, size.height * (1f - b.toFloat() / 100f)), strokeWidth = 3f)
        }
    }
}
