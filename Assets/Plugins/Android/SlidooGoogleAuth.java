package com.slidoo.auth;

import android.app.Activity;
import android.os.Handler;
import android.os.Looper;
import androidx.credentials.*;
import androidx.credentials.exceptions.GetCredentialException;
import androidx.credentials.exceptions.ClearCredentialException;
import com.google.android.libraries.identity.googleid.*;
import com.google.firebase.auth.*;
import com.google.firebase.firestore.FirebaseFirestore;
import com.unity3d.player.UnityPlayer;
import org.json.JSONObject;

@androidx.annotation.Keep
public final class SlidooGoogleAuth {
    public static boolean signOut() {
        try { FirebaseAuth.getInstance().signOut(); }
        catch (Exception e) { return false; }
        Activity activity = UnityPlayer.currentActivity;
        if (activity != null) activity.runOnUiThread(() -> {
            try {
                CredentialManager.create(activity).clearCredentialStateAsync(
                    new ClearCredentialStateRequest(), null,
                    command -> new Handler(Looper.getMainLooper()).post(command),
                    new CredentialManagerCallback<Void, ClearCredentialException>() {
                        public void onResult(Void result) { }
                        public void onError(ClearCredentialException error) { }
                    });
            } catch (Exception ignored) { /* Firebase is already signed out. */ }
        });
        return true;
    }
    // Keep login independent of Firestore availability, including on session restore.
    private static void syncEmail(FirebaseUser user) {
        if (user == null || !user.isEmailVerified()) return;
        String email = user.getEmail();
        if (email == null || email.isEmpty()) return;
        try {
            FirebaseFirestore.getInstance().collection("playerEmails").document(user.getUid())
                .set(java.util.Collections.singletonMap("email", email))
                .addOnFailureListener(error -> android.util.Log.w("SlidooAuth",
                    "Email sync failed. Check Firestore rules and connection."));
        } catch (RuntimeException error) {
            android.util.Log.w("SlidooAuth", "Firestore unavailable for email sync.");
        }
    }
    private static void reply(String target, String state, FirebaseUser user) {
        syncEmail(user);
        try {
            JSONObject result = new JSONObject();
            result.put("state", state);
            result.put("uid", user == null ? "" : user.getUid());
            result.put("displayName", user == null ? "" : user.getDisplayName());
            result.put("email", user == null || user.getEmail() == null ? "" : user.getEmail());
            result.put("photoUrl", user == null || user.getPhotoUrl() == null ? "" : user.getPhotoUrl().toString());
            UnityPlayer.UnitySendMessage(target, "OnGoogleAuthResult", result.toString());
        } catch (Exception ignored) { }
    }
    public static void signIn(String target) {
        Activity activity = UnityPlayer.currentActivity;
        activity.runOnUiThread(() -> {
            try {
                int id = activity.getResources().getIdentifier("default_web_client_id", "string", activity.getPackageName());
                if (id == 0) { reply(target, "Missing Web OAuth client configuration", null); return; }
                GetSignInWithGoogleOption option = new GetSignInWithGoogleOption.Builder(activity.getString(id)).build();
                GetCredentialRequest request = new GetCredentialRequest.Builder().addCredentialOption(option).build();
                CredentialManager.create(activity).getCredentialAsync(activity, request, null,
                    command -> new Handler(Looper.getMainLooper()).post(command),
                    new CredentialManagerCallback<GetCredentialResponse, GetCredentialException>() {
                        public void onResult(GetCredentialResponse response) {
                            try {
                                Credential credential = response.getCredential();
                                if (!(credential instanceof CustomCredential) || !GoogleIdTokenCredential.TYPE_GOOGLE_ID_TOKEN_CREDENTIAL.equals(credential.getType())) {
                                    reply(target, "Unsupported sign-in response", null); return;
                                }
                                String token = GoogleIdTokenCredential.createFrom(credential.getData()).getIdToken();
                                FirebaseAuth.getInstance().signInWithCredential(GoogleAuthProvider.getCredential(token, null))
                                    .addOnCompleteListener(task -> {
                                        if (task.isSuccessful()) reply(target,"Signed in",task.getResult().getUser());
                                        else reply(target,"Sign-in failed. Check connection and Firebase configuration.",null);
                                    });
                            } catch (Exception e) { reply(target,"Could not complete Google sign-in",null); }
                        }
                        public void onError(GetCredentialException error) { reply(target,"Sign-in cancelled or unavailable",null); }
                    });
            } catch (Exception e) { reply(target,"Google sign-in unavailable. Check Android configuration.",null); }
        });
    }
    public static void currentUser(String target) {
        try { FirebaseUser user=FirebaseAuth.getInstance().getCurrentUser(); reply(target,user==null?"Sign in with Google":"Signed in",user); }
        catch(Exception e) { reply(target,"Firebase is not configured",null); }
    }
    public static String emailForUser(String uid) {
        FirebaseUser user = FirebaseAuth.getInstance().getCurrentUser();
        return user != null && user.getUid().equals(uid) && user.getEmail() != null
            ? user.getEmail() : "";
    }
}
