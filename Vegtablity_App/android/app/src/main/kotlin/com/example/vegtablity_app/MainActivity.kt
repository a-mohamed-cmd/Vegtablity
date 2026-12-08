package com.example.vegtablity_app

import android.Manifest
import android.content.Intent
import android.content.pm.ApplicationInfo
import android.content.pm.PackageManager
import android.net.Uri
import android.os.Build
import android.provider.Settings
import androidx.core.app.ActivityCompat
import androidx.core.content.ContextCompat
import io.flutter.embedding.android.FlutterActivity
import io.flutter.embedding.engine.FlutterEngine
import io.flutter.plugin.common.MethodChannel
import java.io.ByteArrayInputStream
import java.security.cert.CertificateFactory
import java.security.cert.X509Certificate

class MainActivity : FlutterActivity() {
    companion object {
        private const val PERMISSION_CHANNEL = "com.vegtablity/app_permissions"
        private const val REQ_CODE_NOTIFICATIONS = 4101
        private const val REQ_CODE_STORAGE = 4102
    }

    private var pendingPermissionResult: MethodChannel.Result? = null
    private var pendingRequestCode: Int = 0

    override fun configureFlutterEngine(flutterEngine: FlutterEngine) {
        super.configureFlutterEngine(flutterEngine)

        MethodChannel(flutterEngine.dartExecutor.binaryMessenger, PERMISSION_CHANNEL)
            .setMethodCallHandler { call, result ->
                when (call.method) {
                    "getPermissionStatus" -> {
                        result.success(buildPermissionStatus())
                    }
                    "requestInstallPackagesPermission" -> {
                        result.success(launchUnknownSourcesSettings())
                    }
                    "requestNotificationPermission" -> {
                        requestRuntimePermission(
                            Manifest.permission.POST_NOTIFICATIONS,
                            REQ_CODE_NOTIFICATIONS,
                            minApi = Build.VERSION_CODES.TIRAMISU,
                            result = result
                        )
                    }
                    "requestStoragePermission" -> {
                        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.Q) {
                            result.success(true)
                        } else {
                            requestRuntimePermission(
                                Manifest.permission.WRITE_EXTERNAL_STORAGE,
                                REQ_CODE_STORAGE,
                                minApi = Build.VERSION_CODES.M,
                                result = result
                            )
                        }
                    }
                    "openAppSettings" -> {
                        result.success(launchAppDetailsSettings())
                    }
                    "getDeviceName" -> {
                        result.success(resolveReadableDeviceName())
                    }
                    else -> result.notImplemented()
                }
            }
    }

    private fun buildPermissionStatus(): Map<String, Any> {
        val canInstall = if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.O) {
            packageManager.canRequestPackageInstalls()
        } else {
            true
        }

        val hasNotification = if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.TIRAMISU) {
            ContextCompat.checkSelfPermission(this, Manifest.permission.POST_NOTIFICATIONS) ==
                PackageManager.PERMISSION_GRANTED
        } else {
            true
        }

        val hasStorage = if (Build.VERSION.SDK_INT in Build.VERSION_CODES.M until Build.VERSION_CODES.Q) {
            ContextCompat.checkSelfPermission(this, Manifest.permission.WRITE_EXTERNAL_STORAGE) ==
                PackageManager.PERMISSION_GRANTED
        } else {
            true
        }

        return mapOf(
            "canRequestPackageInstalls" to canInstall,
            "hasNotificationPermission" to hasNotification,
            "hasStoragePermission" to hasStorage,
            "isDebugSigned" to isApkDebugSigned(),
            "sdkInt" to Build.VERSION.SDK_INT
        )
    }

    private fun resolveReadableDeviceName(): String {
        return try {
            val globalName = if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.N_MR1) {
                Settings.Global.getString(contentResolver, Settings.Global.DEVICE_NAME)
            } else {
                null
            }
            if (!globalName.isNullOrBlank()) {
                globalName.trim()
            } else {
                val manufacturer = (Build.MANUFACTURER ?: "").trim()
                val model = (Build.MODEL ?: "").trim()
                when {
                    model.isNotEmpty() && manufacturer.isNotEmpty() &&
                        model.lowercase().startsWith(manufacturer.lowercase()) -> model
                    model.isNotEmpty() && manufacturer.isNotEmpty() -> "$manufacturer $model"
                    model.isNotEmpty() -> model
                    else -> "Android-POS"
                }
            }
        } catch (_: Exception) {
            (Build.MODEL ?: "Android-POS").trim()
        }
    }

    private fun launchUnknownSourcesSettings(): Boolean {
        if (Build.VERSION.SDK_INT < Build.VERSION_CODES.O) return true
        if (packageManager.canRequestPackageInstalls()) return true
        return try {
            val intent = Intent(
                Settings.ACTION_MANAGE_UNKNOWN_APP_SOURCES,
                Uri.parse("package:$packageName")
            ).apply {
                addFlags(Intent.FLAG_ACTIVITY_NEW_TASK)
            }
            startActivity(intent)
            true
        } catch (_: Exception) {
            launchAppDetailsSettings()
        }
    }

    private fun launchAppDetailsSettings(): Boolean {
        return try {
            val intent = Intent(
                Settings.ACTION_APPLICATION_DETAILS_SETTINGS,
                Uri.parse("package:$packageName")
            ).apply {
                addFlags(Intent.FLAG_ACTIVITY_NEW_TASK)
            }
            startActivity(intent)
            true
        } catch (_: Exception) {
            false
        }
    }

    private fun requestRuntimePermission(
        permission: String,
        requestCode: Int,
        minApi: Int,
        result: MethodChannel.Result
    ) {
        if (Build.VERSION.SDK_INT < minApi) {
            result.success(true)
            return
        }
        if (ContextCompat.checkSelfPermission(this, permission) == PackageManager.PERMISSION_GRANTED) {
            result.success(true)
            return
        }
        pendingPermissionResult?.success(false)
        pendingPermissionResult = result
        pendingRequestCode = requestCode
        ActivityCompat.requestPermissions(this, arrayOf(permission), requestCode)
    }

    override fun onRequestPermissionsResult(
        requestCode: Int,
        permissions: Array<out String>,
        grantResults: IntArray
    ) {
        super.onRequestPermissionsResult(requestCode, permissions, grantResults)
        if (pendingPermissionResult != null && requestCode == pendingRequestCode) {
            val granted = grantResults.isNotEmpty() && grantResults[0] == PackageManager.PERMISSION_GRANTED
            pendingPermissionResult?.success(granted)
            pendingPermissionResult = null
            pendingRequestCode = 0
        }
    }

    @Suppress("DEPRECATION")
    private fun isApkDebugSigned(): Boolean {
        if ((applicationInfo.flags and ApplicationInfo.FLAG_DEBUGGABLE) != 0) {
            return true
        }
        return try {
            val signatures = if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.P) {
                val pkgInfo = packageManager.getPackageInfo(
                    packageName,
                    PackageManager.GET_SIGNING_CERTIFICATES
                )
                val signingInfo = pkgInfo.signingInfo
                if (signingInfo?.hasMultipleSigners() == true) {
                    signingInfo.apkContentsSigners
                } else {
                    signingInfo?.signingCertificateHistory
                }
            } else {
                packageManager.getPackageInfo(packageName, PackageManager.GET_SIGNATURES).signatures
            }
            val certFactory = CertificateFactory.getInstance("X.509")
            signatures?.any { sig ->
                val cert = certFactory.generateCertificate(ByteArrayInputStream(sig.toByteArray())) as? X509Certificate
                val subject = cert?.subjectX500Principal?.name ?: ""
                subject.contains("CN=Android Debug", ignoreCase = true)
            } == true
        } catch (_: Exception) {
            false
        }
    }
}
