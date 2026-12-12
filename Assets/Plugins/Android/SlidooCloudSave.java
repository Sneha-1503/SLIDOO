package com.slidoo.auth;

import com.google.firebase.auth.FirebaseAuth;
import com.google.firebase.auth.FirebaseUser;
import com.google.firebase.firestore.*;
import com.unity3d.player.UnityPlayer;
import java.util.HashMap;
import java.util.Map;
import org.json.JSONObject;

/** Uses the SAME native Firebase session as SlidooGoogleAuth. No tokens cross to Unity. */
@androidx.annotation.Keep
public final class SlidooCloudSave {
    private static JSONObject result(String uid, String request, String state, long revision, String payload) throws Exception {
        JSONObject json = new JSONObject();
        json.put("uid", uid); json.put("request", request); json.put("state", state);
        json.put("revision", revision); json.put("payload", payload);
        return json;
    }
    private static void send(String target, JSONObject json) {
        UnityPlayer.UnitySendMessage(target, "OnCloudSaveResult", json.toString());
    }
    private static void error(String target, String uid, String request, Exception error) {
        try {
            String code = error instanceof FirebaseFirestoreException
                ? ((FirebaseFirestoreException)error).getCode().name() : "UNAVAILABLE";
            send(target, result(uid, request, code, 0, ""));
        } catch (Exception ignored) { }
    }
    public static void sync(String target, String uid, String request, long expectedRevision, String payload) {
        try {
            FirebaseUser user = FirebaseAuth.getInstance().getCurrentUser();
            if (user == null || !uid.equals(user.getUid())) {
                send(target, result(uid, request, "UNAUTHENTICATED", 0, "")); return;
            }
            FirebaseFirestore db = FirebaseFirestore.getInstance();
            DocumentReference ref = db.collection("playerSaves").document(uid);
            db.runTransaction(transaction -> {
                DocumentSnapshot snapshot = transaction.get(ref);
                long revision = snapshot.exists() && snapshot.getLong("revision") != null ? snapshot.getLong("revision") : 0;
                String remote = snapshot.exists() ? snapshot.getString("payload") : "";
                try {
                    if (snapshot.exists() && (!Long.valueOf(1).equals(snapshot.getLong("schema")) || remote == null))
                        return result(uid, request, "UNSUPPORTED_SAVE", revision, "");
                    // Identical content also acknowledges a write whose reply was lost.
                    if (snapshot.exists() && payload.equals(remote))
                        return result(uid, request, "synced", revision, payload);
                    if ((snapshot.exists() && revision != expectedRevision) || (!snapshot.exists() && expectedRevision > 0))
                        return result(uid, request, "conflict", revision, remote == null ? "" : remote);
                    Map<String, Object> data = new HashMap<>();
                    data.put("schema", 1L); data.put("revision", revision + 1);
                    data.put("payload", payload); data.put("updatedAt", FieldValue.serverTimestamp());
                    transaction.set(ref, data);
                    return result(uid, request, "synced", revision + 1, payload);
                } catch (Exception e) {
                    throw new FirebaseFirestoreException("Invalid save response", FirebaseFirestoreException.Code.DATA_LOSS, e);
                }
            }).addOnSuccessListener(json -> send(target, json))
              .addOnFailureListener(e -> error(target, uid, request, e));
        } catch (Exception e) { error(target, uid, request, e); }
    }
}
