package com.controlify.app

import androidx.compose.foundation.BorderStroke
import androidx.compose.foundation.background
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material3.*
import androidx.compose.runtime.Composable
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Brush
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp

object Studio {
    val Background get() = MobileAppearance.palette.canvas
    val Surface = Color(0xFF141B28)
    val Raised = Color(0xFF1C2636)
    val Border = Color.White.copy(alpha = .10f)
    val Ink = Color(0xFFF5F7FB)
    val Muted = Color(0xFF9BA8BA)
    val Accent get() = MobileAppearance.palette.accent
    val Green = Color(0xFF74C69D)
}

@Composable
fun StudioTheme(content: @Composable () -> Unit) {
    MaterialTheme(colorScheme = darkColorScheme(primary = Studio.Accent, onPrimary = Studio.Background,
        background = Studio.Background, surface = Studio.Surface, onSurface = Studio.Ink,
        surfaceVariant = Studio.Raised, onSurfaceVariant = Studio.Muted, outline = Studio.Border), content = content)
}

@Composable
fun StudioPanel(modifier: Modifier = Modifier, content: @Composable ColumnScope.() -> Unit) {
    Surface(modifier, shape = RoundedCornerShape(28.dp), color = Studio.Surface.copy(alpha = .82f), shadowElevation = 12.dp, border = BorderStroke(1.dp, Studio.Border)) {
        Column(Modifier.background(Brush.linearGradient(listOf(Color.White.copy(alpha = .055f), Color.Transparent, Color(0xFF6983DE).copy(alpha=.035f)))).padding(22.dp), content = content)
    }
}

@Composable
fun Eyebrow(text: String) { Text(text.uppercase(), color = Studio.Muted, fontSize = 11.sp, letterSpacing = 1.8.sp, fontWeight = FontWeight.Medium) }

@Composable
fun PageHeading(title: String, subtitle: String) {
    Text(title, fontSize = 30.sp, fontWeight = FontWeight.Light, color = Studio.Ink)
    Spacer(Modifier.height(6.dp))
    Text(subtitle, color = Studio.Muted, fontSize = 14.sp)
    Spacer(Modifier.height(24.dp))
}
