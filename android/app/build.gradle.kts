plugins {
    id("com.android.application")
    id("org.jetbrains.kotlin.android")
    id("org.jetbrains.kotlin.plugin.compose")
}

android {
    namespace = "com.controlify.app"
    compileSdk = 35
    defaultConfig { applicationId = "com.controlify.app"; minSdk = 26; targetSdk = 35; versionCode = 111; versionName = "0.5.1-alpha" }
    buildFeatures { compose = true; buildConfig = true }
    sourceSets["main"].assets.srcDir("../../frontend/dist")
    compileOptions { sourceCompatibility = JavaVersion.VERSION_17; targetCompatibility = JavaVersion.VERSION_17 }
    kotlinOptions { jvmTarget = "17" }
}

tasks.register("requireBuiltInterface") {
    doLast { check(file("../../frontend/dist/index.html").isFile) { "Build frontend first: npm ci and npm run build in frontend/" } }
}
tasks.named("preBuild") { dependsOn("requireBuiltInterface") }

dependencies {
    implementation(platform("androidx.compose:compose-bom:2024.12.01"))
    implementation("androidx.activity:activity-compose:1.9.3")
    implementation("androidx.compose.material3:material3")
    implementation("androidx.compose.ui:ui-tooling-preview")
    implementation("com.squareup.okhttp3:okhttp:4.12.0")
    implementation("com.journeyapps:zxing-android-embedded:4.3.0")
    testImplementation("junit:junit:4.13.2")
    implementation("androidx.webkit:webkit:1.12.1")
}
