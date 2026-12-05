package com.controlify.app

import android.content.Context
import android.content.Intent
import android.content.pm.PackageManager
import android.net.Uri
import android.os.Build
import android.provider.Settings
import androidx.core.content.FileProvider
import androidx.compose.runtime.*
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.withContext
import okhttp3.OkHttpClient
import okhttp3.Request
import org.json.JSONArray
import org.json.JSONObject
import java.io.File
import java.security.MessageDigest
import java.util.concurrent.TimeUnit

class AppUpdater(private val context:Context) {
    var status by mutableStateOf("Vérification des mises à jour…")
        private set
    var available by mutableStateOf(false)
        private set
    var busy by mutableStateOf(false)
        private set
    private var apk:File?=null
    private val http=OkHttpClient.Builder().callTimeout(10,TimeUnit.MINUTES).build()
    suspend fun check() {
        if(busy) return
        busy=true
        try {
            status="Recherche d'une mise à jour…"
            val asset=withContext(Dispatchers.IO) {
                val request=Request.Builder().url("https://api.github.com/repos/Alln13k/Controlify/releases?per_page=30").header("User-Agent","Controlify-Updater").build()
                val releases=http.newCall(request).execute().use {response->check(response.isSuccessful){"GitHub : ${response.code}"};JSONArray(response.body!!.string())}
                (0 until releases.length()).map{releases.getJSONObject(it)}.filter{!it.optBoolean("draft") && newer(it.optString("tag_name"),BuildConfig.VERSION_NAME)}.sortedWith(compareByDescending<JSONObject>{version(it.optString("tag_name"))[0]}.thenByDescending{version(it.optString("tag_name"))[1]}.thenByDescending{version(it.optString("tag_name"))[2]}).firstOrNull()?.let {release->
                    val assets=release.getJSONArray("assets")
                    (0 until assets.length()).map{assets.getJSONObject(it)}.firstOrNull{it.getString("name").startsWith("Controlify-Android-") && it.getString("name").endsWith(".apk")}
                }
            }
            if(asset==null) {status="Application à jour";return}
            status="Téléchargement de la mise à jour…"
            apk=withContext(Dispatchers.IO) {download(asset)}
            available=true
            status="Mise à jour prête : confirmer l'installation Android"
            install()
        } catch(e:Exception) {status="Mise à jour : ${e.message}"}
        finally {busy=false}
    }
    private fun download(asset:JSONObject):File {
        val url=asset.getString("browser_download_url")
        check(url.startsWith("https://github.com/Alln13k/Controlify/releases/download/")){"Source refusée"}
        val digest=asset.optString("digest")
        check(digest.startsWith("sha256:")){"Empreinte SHA-256 absente"}
        val dir=File(context.cacheDir,"updates").apply{mkdirs()}
        val file=File(dir,"Controlify-update.apk")
        http.newCall(Request.Builder().url(url).build()).execute().use {response->
            check(response.isSuccessful){"Téléchargement : ${response.code}"}
            response.body!!.byteStream().use{input->file.outputStream().use{output->input.copyTo(output)}}
        }
        val hash=MessageDigest.getInstance("SHA-256")
        file.inputStream().use{input->val buffer=ByteArray(65536);var n=input.read(buffer);while(n>=0){hash.update(buffer,0,n);n=input.read(buffer)}}
        check(hash.digest().joinToString(""){"%02x".format(it)}.equals(digest.removePrefix("sha256:"),true)){"Empreinte incorrecte"}
        @Suppress("DEPRECATION")
        val flags=if(Build.VERSION.SDK_INT>=28) PackageManager.GET_SIGNING_CERTIFICATES else PackageManager.GET_SIGNATURES
        @Suppress("DEPRECATION")
        val archive=context.packageManager.getPackageArchiveInfo(file.absolutePath,flags) ?: error("APK invalide")
        check(archive.packageName==context.packageName){"Application incorrecte"}
        @Suppress("DEPRECATION")
        val code=if(Build.VERSION.SDK_INT>=28) archive.longVersionCode else archive.versionCode.toLong()
        check(code>BuildConfig.VERSION_CODE){"Version APK non supérieure"}
        @Suppress("DEPRECATION")
        val installed=context.packageManager.getPackageInfo(context.packageName,flags)
        @Suppress("DEPRECATION")
        val old=if(Build.VERSION.SDK_INT>=28) installed.signingInfo!!.apkContentsSigners else installed.signatures
        @Suppress("DEPRECATION")
        val next=if(Build.VERSION.SDK_INT>=28) archive.signingInfo!!.apkContentsSigners else archive.signatures
        check(old!!.toSet()==next!!.toSet()){ "Signature APK incompatible avec cette installation" }
        return file
    }
    fun install() {
        try {
            val file=apk ?: return
            if(Build.VERSION.SDK_INT>=26 && !context.packageManager.canRequestPackageInstalls()) {
                status="Autorisez Controlify à installer des applications, puis appuyez sur Installer"
                context.startActivity(Intent(Settings.ACTION_MANAGE_UNKNOWN_APP_SOURCES,Uri.parse("package:${context.packageName}")).addFlags(Intent.FLAG_ACTIVITY_NEW_TASK));return
            }
            val uri=FileProvider.getUriForFile(context,context.packageName+".updates",file)
            context.startActivity(Intent(Intent.ACTION_VIEW).setDataAndType(uri,"application/vnd.android.package-archive").addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION or Intent.FLAG_ACTIVITY_NEW_TASK))
        } catch(e:Exception){status="Installation : ${e.message}"}
    }
    companion object {
        fun version(tag:String)=tag.removePrefix("v").substringBefore('-').split('.').take(3).map{it.toIntOrNull() ?: -1}.let{it+List((3-it.size).coerceAtLeast(0)){0}}
        fun newer(tag:String,current:String):Boolean {val a=version(tag);val b=version(current);if(a.any{it<0})return false;for(i in 0..2){if(a[i]!=b[i])return a[i]>b[i]};return false}
    }
}
