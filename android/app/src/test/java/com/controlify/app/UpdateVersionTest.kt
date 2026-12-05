package com.controlify.app
import org.junit.Assert.*
import org.junit.Test
class UpdateVersionTest {
    @Test fun comparesNumericallyAndIgnoresSameVersion() {
        assertTrue(AppUpdater.newer("v0.5.10-alpha","0.5.9-alpha"))
        assertFalse(AppUpdater.newer("v0.5.3-alpha","0.5.4-alpha"))
        assertFalse(AppUpdater.newer("v0.5.4-alpha","0.5.4-alpha"))
        assertFalse(AppUpdater.newer("garbage","0.5.4-alpha"))
    }
}
