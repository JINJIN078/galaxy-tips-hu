package com.galaxytipshub.app;

import android.annotation.SuppressLint;
import android.app.Activity;
import android.content.ActivityNotFoundException;
import android.content.Intent;
import android.content.pm.PackageManager;
import android.net.Uri;
import android.os.Bundle;
import android.provider.Settings;
import android.webkit.JavascriptInterface;
import android.webkit.ValueCallback;
import android.webkit.WebChromeClient;
import android.webkit.WebResourceRequest;
import android.webkit.WebSettings;
import android.webkit.WebView;
import android.webkit.WebViewClient;
import android.widget.Toast;

import org.json.JSONObject;

import java.io.ByteArrayOutputStream;
import java.io.InputStream;
import java.nio.charset.StandardCharsets;

public class MainActivity extends Activity {

    private static final int FILE_CHOOSER_REQ = 4021;
    private WebView webView;
    private ValueCallback<Uri[]> filePathCallback;

    @SuppressLint({"SetJavaScriptEnabled", "AddJavascriptInterface"})
    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);

        webView = new WebView(this);
        setContentView(webView);

        WebSettings ws = webView.getSettings();
        ws.setJavaScriptEnabled(true);
        ws.setDomStorageEnabled(true);
        ws.setAllowFileAccess(true);
        ws.setAllowFileAccessFromFileURLs(true);
        ws.setAllowUniversalAccessFromFileURLs(false);
        ws.setMixedContentMode(WebSettings.MIXED_CONTENT_COMPATIBILITY_MODE);
        ws.setCacheMode(WebSettings.LOAD_DEFAULT);
        ws.setUseWideViewPort(true);
        ws.setLoadWithOverviewMode(true);
        ws.setSupportZoom(false);

        webView.addJavascriptInterface(new GalaxyNativeBridge(), "GalaxyNativeBridge");

        webView.setWebViewClient(new WebViewClient() {
            @Override
            public boolean shouldOverrideUrlLoading(WebView view, WebResourceRequest request) {
                Uri uri = request.getUrl();
                String url = uri != null ? uri.toString() : "";
                if (url.startsWith("file:///android_asset/")) {
                    return false;
                }
                openExternalUri(url);
                return true;
            }
        });

        webView.setWebChromeClient(new WebChromeClient() {
            @Override
            public boolean onShowFileChooser(
                    WebView view,
                    ValueCallback<Uri[]> callback,
                    FileChooserParams params) {
                if (filePathCallback != null) {
                    filePathCallback.onReceiveValue(null);
                }
                filePathCallback = callback;
                try {
                    Intent chooser = params.createIntent();
                    startActivityForResult(chooser, FILE_CHOOSER_REQ);
                    return true;
                } catch (ActivityNotFoundException e) {
                    filePathCallback = null;
                    return false;
                }
            }
        });

        if (savedInstanceState != null) {
            webView.restoreState(savedInstanceState);
        } else {
            webView.loadUrl("file:///android_asset/www/index.html");
        }
    }

    @Override
    protected void onSaveInstanceState(Bundle outState) {
        super.onSaveInstanceState(outState);
        if (webView != null) {
            webView.saveState(outState);
        }
    }

    @Override
    protected void onActivityResult(int requestCode, int resultCode, Intent data) {
        super.onActivityResult(requestCode, resultCode, data);
        if (requestCode == FILE_CHOOSER_REQ && filePathCallback != null) {
            Uri[] results = WebChromeClient.FileChooserParams.parseResult(resultCode, data);
            filePathCallback.onReceiveValue(results);
            filePathCallback = null;
        }
    }

    @Override
    @SuppressWarnings("deprecation")
    public void onBackPressed() {
        if (webView != null && webView.canGoBack()) {
            webView.goBack();
        } else {
            super.onBackPressed();
        }
    }

    @Override
    protected void onDestroy() {
        if (webView != null) {
            webView.destroy();
            webView = null;
        }
        super.onDestroy();
    }

    private void openExternalUri(String url) {
        if (url == null || url.isEmpty()) return;
        try {
            Intent intent;
            if (url.startsWith("intent:")) {
                intent = Intent.parseUri(url, Intent.URI_INTENT_SCHEME);
            } else {
                intent = new Intent(Intent.ACTION_VIEW, Uri.parse(url));
            }
            intent.addFlags(Intent.FLAG_ACTIVITY_NEW_TASK);
            startActivity(intent);
        } catch (Exception e) {
            // Try fallback browser URL if intent:// carried S.browser_fallback_url
            try {
                if (url.startsWith("intent:")) {
                    Intent parsed = Intent.parseUri(url, Intent.URI_INTENT_SCHEME);
                    String fallback = parsed.getStringExtra("browser_fallback_url");
                    if (fallback != null && !fallback.isEmpty()) {
                        Intent web = new Intent(Intent.ACTION_VIEW, Uri.parse(fallback));
                        web.addFlags(Intent.FLAG_ACTIVITY_NEW_TASK);
                        startActivity(web);
                        return;
                    }
                }
            } catch (Exception ignored) { }
            runOnUiThread(() ->
                Toast.makeText(MainActivity.this, "Thiết bị chưa cài ứng dụng đích.", Toast.LENGTH_SHORT).show()
            );
        }
    }

    public final class GalaxyNativeBridge {

        @JavascriptInterface
        public String getOfflineCatalogJson() {
            try (InputStream is = getAssets().open("www/data/catalog.json");
                 ByteArrayOutputStream baos = new ByteArrayOutputStream()) {
                byte[] buf = new byte[8192];
                int read;
                while ((read = is.read(buf)) != -1) {
                    baos.write(buf, 0, read);
                }
                return new String(baos.toByteArray(), StandardCharsets.UTF_8);
            } catch (Exception e) {
                return "";
            }
        }

        @JavascriptInterface
        public boolean isPackageInstalled(String packageName) {
            if (packageName == null || packageName.isEmpty()) return false;
            try {
                getPackageManager().getPackageInfo(packageName, 0);
                return true;
            } catch (PackageManager.NameNotFoundException e) {
                return false;
            }
        }

        @JavascriptInterface
        public boolean openAction(String actionJson) {
            try {
                JSONObject obj = new JSONObject(actionJson);
                String pkg = obj.optString("packageName", "");
                String intentUri = obj.optString("androidIntentUri", "");
                String id = obj.optString("id", "");
                PackageManager pm = getPackageManager();

                // 1. Direct launch if a dedicated Samsung/Good Lock app package is installed
                if (!pkg.isEmpty() && !"com.android.settings".equals(pkg) && !"com.google.android.gms".equals(pkg)) {
                    Intent launchIntent = pm.getLaunchIntentForPackage(pkg);
                    if (launchIntent != null) {
                        launchIntent.addFlags(Intent.FLAG_ACTIVITY_NEW_TASK);
                        startActivity(launchIntent);
                        return true;
                    }
                }

                // 2. Direct Android / Samsung Settings actions natively inside APK
                if ("samsung-privacy".equals(id)) {
                    if (tryStartAction(Settings.ACTION_PRIVACY_SETTINGS)) return true;
                } else if ("location-scanning".equals(id)) {
                    if (tryStartAction(Settings.ACTION_LOCATION_SOURCE_SETTINGS)) return true;
                } else if ("device-care".equals(id)) {
                    if (tryStartAction("com.samsung.android.sm.ACTION_BATTERY")) return true;
                    if (tryStartAction(Intent.ACTION_POWER_USAGE_SUMMARY)) return true;
                } else if ("dev-options".equals(id)) {
                    if (tryStartAction(Settings.ACTION_APPLICATION_DEVELOPMENT_SETTINGS)) return true;
                    if (tryStartAction(Settings.ACTION_DEVICE_INFO_SETTINGS)) return true;
                }

                // 3. Parse explicit Android intent:// URI if resolvable
                if (!intentUri.isEmpty()) {
                    try {
                        Intent parsed = Intent.parseUri(intentUri, Intent.URI_INTENT_SCHEME);
                        parsed.addFlags(Intent.FLAG_ACTIVITY_NEW_TASK);
                        if (parsed.resolveActivity(pm) != null) {
                            startActivity(parsed);
                            return true;
                        }
                    } catch (Exception ignored) { }
                }
            } catch (Exception ignored) { }
            return false;
        }

        private boolean tryStartAction(String action) {
            try {
                Intent i = new Intent(action);
                i.addFlags(Intent.FLAG_ACTIVITY_NEW_TASK);
                if (i.resolveActivity(getPackageManager()) != null) {
                    startActivity(i);
                    return true;
                }
            } catch (Exception ignored) { }
            return false;
        }
    }
}
