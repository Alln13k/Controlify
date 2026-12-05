package com.controlify.app
import androidx.compose.foundation.*
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material3.*
import androidx.compose.runtime.Composable
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Brush
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp

@Composable
fun WorketThemePicker(select:(MobilePalette)->Unit) {
    BoxWithConstraints(Modifier.fillMaxWidth()) {
        val columns=if(maxWidth<600.dp) 2 else 4
        Column(verticalArrangement=Arrangement.spacedBy(12.dp)) {
            worketPalettes.chunked(columns).forEach {row->
                Row(horizontalArrangement=Arrangement.spacedBy(12.dp)) {
                    row.forEach {palette->
                        val preview=if(MobileAppearance.light) worketLightPalettes.first{it.id==palette.id} else palette
                        val selected=MobileAppearance.palette.id==palette.id
                        Surface(selected=selected,onClick={select(palette)},modifier=Modifier.weight(1f),shape=RoundedCornerShape(12.dp),color=Studio.Surface,border=BorderStroke(1.dp,if(selected) Studio.Accent else Studio.Border)) {
                            Column(Modifier.padding(10.dp)) {
                                Column(Modifier.fillMaxWidth().height(64.dp).background(Brush.linearGradient(listOf(preview.glow.copy(alpha=.35f),preview.canvas,preview.cool.copy(alpha=.25f))),RoundedCornerShape(6.dp)).padding(8.dp)) {
                                    Box(Modifier.fillMaxWidth().height(5.dp).background(preview.accent.copy(alpha=.6f),RoundedCornerShape(2.dp)))
                                    Spacer(Modifier.height(9.dp))
                                    Row(horizontalArrangement=Arrangement.spacedBy(6.dp)) {repeat(3){Box(Modifier.weight(1f).height(28.dp).background(preview.accent.copy(alpha=.16f),RoundedCornerShape(4.dp)))}}
                                }
                                Spacer(Modifier.height(8.dp))
                                Text(palette.name+(if(selected) "  ✓" else ""),fontSize=13.sp,color=Studio.Ink)
                            }
                        }
                    }
                }
            }
        }
    }
}
