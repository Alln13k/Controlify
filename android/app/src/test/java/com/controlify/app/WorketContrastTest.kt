package com.controlify.app
import androidx.compose.ui.graphics.luminance
import org.junit.Assert.assertTrue
import org.junit.Test

class WorketContrastTest {
    @Test fun textRemainsReadableAcrossAllWorketPalettes() {
        try {
            for(light in listOf(false,true)) for(palette in worketPalettes) {
                MobileAppearance.light=light;MobileAppearance.palette=palette
                for(background in listOf(Studio.Background,Studio.Surface)) {
                    val a=Studio.Ink.luminance();val b=background.luminance()
                    val contrast=(maxOf(a,b)+.05f)/(minOf(a,b)+.05f)
                    assertTrue("${palette.id} light=$light contrast=$contrast",contrast>=4.5f)
                }
            }
        } finally {MobileAppearance.light=false;MobileAppearance.palette=worketPalettes.first()}
    }
}
