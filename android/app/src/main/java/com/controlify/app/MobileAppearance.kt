package com.controlify.app

import androidx.compose.runtime.*
import androidx.compose.ui.graphics.Color

// Palette values copied from Worket's MIT-licensed themes.ts.
data class MobilePalette(val id:String,val name:String,val canvas:Color,val accent:Color,val glow:Color,val cool:Color)
val worketPalettes=listOf(
    MobilePalette("graphite","Graphite",Color(0xFF1b1c20),Color(0xFF3d9bff),Color(0xFF3d6db3),Color(0xFF4a505c)),
    MobilePalette("horizon","Horizon",Color(0xFF0c0f15),Color(0xFFf0a04f),Color(0xFFf08c32),Color(0xFF4696aa)),
    MobilePalette("ocean","Océan",Color(0xFF08111d),Color(0xFF4c9bff),Color(0xFF1f5fbf),Color(0xFF0f8fa0)),
    MobilePalette("foret","Forêt",Color(0xFF0d130e),Color(0xFF6cc184),Color(0xFF3f7f4a),Color(0xFF2f6f5a)),
    MobilePalette("aurore","Aurore",Color(0xFF130e18),Color(0xFFee8cc4),Color(0xFFb04a85),Color(0xFF6a4fc0)),
    MobilePalette("sable","Sable",Color(0xFF15120d),Color(0xFFe0a55e),Color(0xFFa8743a),Color(0xFF7a6448)),
    MobilePalette("minuit","Minuit",Color(0xFF000000),Color(0xFF2fd3e6),Color(0xFF0e7f8f),Color(0xFF2a35b0)),
    MobilePalette("cerise","Cerise",Color(0xFF140a0d),Color(0xFFff5d7d),Color(0xFFb0304f),Color(0xFF6a2f58))
)
object MobileAppearance {
    var palette by mutableStateOf(worketPalettes.first())
    var light by mutableStateOf(false)
    val active get()=if(light) worketLightPalettes.first{it.id==palette.id} else palette
}

