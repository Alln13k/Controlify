package com.controlify.app

import androidx.compose.foundation.BorderStroke
import androidx.compose.foundation.background
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material3.*
import androidx.compose.runtime.Composable
import androidx.compose.runtime.CompositionLocalProvider
import androidx.compose.ui.text.TextStyle
import androidx.compose.ui.text.font.Font
import androidx.compose.ui.text.font.FontFamily
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Brush
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp

object Studio {
    val Background get() = MobileAppearance.active.canvas
    val Surface get() = if(MobileAppearance.light) Color(0xFFF6F7FA) else Color(0xFF1E232E)
    val Raised get() = if(MobileAppearance.light) Color(0xFFE5E5E8) else Color(0xFF222733)
    val Border get() = if(MobileAppearance.light) Color(0xFF161A22).copy(alpha=.08f) else Color.White.copy(alpha=.09f)
    val Ink get() = if(MobileAppearance.light) Color(0xFF161A22) else Color(0xFFEDF0F5)
    val Muted get() = if(MobileAppearance.light) Color(0xFF4B5365) else Color(0xFFA3ABBB)
    val Accent get() = MobileAppearance.active.accent
    val Green = Color(0xFF74C69D)
}

@Composable
fun StudioTheme(content: @Composable () -> Unit) {
    val family=FontFamily(Font(R.font.bricolage_regular,FontWeight.Normal),Font(R.font.bricolage_semibold,FontWeight.SemiBold))
    val body=TextStyle(fontFamily=family,fontSize=14.sp,lineHeight=21.sp)
    val title=body.copy(fontWeight=FontWeight.SemiBold)
    val colors=if(MobileAppearance.light) lightColorScheme() else darkColorScheme()
    MaterialTheme(colorScheme=colors.copy(primary=Studio.Accent,onPrimary=if(MobileAppearance.light) Color.White else Color(0xFF081322),secondary=Studio.Accent,onSecondary=Studio.Ink,
        background=Studio.Background,onBackground=Studio.Ink,surface=Studio.Surface,onSurface=Studio.Ink,
        surfaceVariant=Studio.Raised,onSurfaceVariant=Studio.Muted,outline=Studio.Border),
        typography=Typography(bodyLarge=body.copy(fontSize=16.sp),bodyMedium=body,bodySmall=body.copy(fontSize=12.sp),titleLarge=title.copy(fontSize=24.sp),titleMedium=title.copy(fontSize=20.sp),titleSmall=title.copy(fontSize=16.sp),headlineLarge=title.copy(fontSize=34.sp),headlineMedium=title.copy(fontSize=24.sp),headlineSmall=title.copy(fontSize=20.sp),labelLarge=title.copy(fontSize=13.sp),labelMedium=body.copy(fontSize=12.sp),labelSmall=body.copy(fontSize=11.sp)),
        shapes=Shapes(extraSmall=RoundedCornerShape(6.dp),small=RoundedCornerShape(9.dp),medium=RoundedCornerShape(12.dp),large=RoundedCornerShape(16.dp),extraLarge=RoundedCornerShape(20.dp))) {
        CompositionLocalProvider(LocalContentColor provides Studio.Ink,LocalTextStyle provides body,content=content)
    }
}

@Composable
fun StudioPanel(modifier: Modifier = Modifier, content: @Composable ColumnScope.() -> Unit) {
    Surface(modifier, shape = RoundedCornerShape(16.dp), color = Studio.Surface.copy(alpha = .78f), contentColor=Studio.Ink,shadowElevation = 4.dp, border = BorderStroke(1.dp, Studio.Border)) {
        Column(Modifier.background(Brush.verticalGradient(listOf(Color.White.copy(alpha=if(MobileAppearance.light) .35f else .045f),Color.Transparent))).padding(20.dp), content = content)
    }
}

@Composable
fun Eyebrow(text: String) { Text(text.uppercase(), color = Studio.Muted, fontSize = 11.sp, letterSpacing = 1.8.sp, fontWeight = FontWeight.Medium) }

@Composable
fun PageHeading(title: String, subtitle: String) {
    Text(title, fontSize = 34.sp, fontWeight = FontWeight.SemiBold, color = Studio.Ink)
    Spacer(Modifier.height(6.dp))
    Text(subtitle, color = Studio.Muted, fontSize = 14.sp)
    Spacer(Modifier.height(24.dp))
}
