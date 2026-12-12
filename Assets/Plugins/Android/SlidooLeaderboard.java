/*
 * Decompiled with CFR 0.152.
 * 
 * Could not load the following classes:
 *  androidx.annotation.Keep
 *  com.google.firebase.auth.FirebaseAuth
 *  com.google.firebase.auth.FirebaseUser
 *  com.google.firebase.firestore.AggregateSource
 *  com.google.firebase.firestore.CollectionReference
 *  com.google.firebase.firestore.DocumentReference
 *  com.google.firebase.firestore.DocumentSnapshot
 *  com.google.firebase.firestore.FirebaseFirestore
 *  com.google.firebase.firestore.FirebaseFirestoreException
 *  com.google.firebase.firestore.Query$Direction
 *  com.google.firebase.firestore.Source
 *  com.unity3d.player.UnityPlayer
 *  org.json.JSONArray
 *  org.json.JSONObject
 */
package com.slidoo.auth;

import androidx.annotation.Keep;
import com.google.firebase.auth.FirebaseAuth;
import com.google.firebase.auth.FirebaseUser;
import com.google.firebase.firestore.AggregateSource;
import com.google.firebase.firestore.CollectionReference;
import com.google.firebase.firestore.DocumentReference;
import com.google.firebase.firestore.DocumentSnapshot;
import com.google.firebase.firestore.FirebaseFirestore;
import com.google.firebase.firestore.FirebaseFirestoreException;
import com.google.firebase.firestore.Query;
import com.google.firebase.firestore.Source;
import com.unity3d.player.UnityPlayer;
import java.util.HashMap;
import org.json.JSONArray;
import org.json.JSONObject;

@Keep
public final class SlidooLeaderboard {
    private static final int TOP_COUNT = 15;

    private static void send(String target, String request, String state, boolean joined, long best, long rank, JSONArray rows) {
        JSONObject result = new JSONObject();
        try {
            result.put("request", (Object)request).put("state", (Object)state).put("joined", joined).put("best", best).put("rank", rank).put("rows", (Object)rows);
            UnityPlayer.UnitySendMessage((String)target, (String)"OnLeaderboardResult", (String)result.toString());
        }
        catch (Exception exception) {
            // empty catch block
        }
    }

    private static void fail(String target, String request, Exception error) {
        String state = error instanceof FirebaseFirestoreException ? ((FirebaseFirestoreException)error).getCode().name() : "UNAVAILABLE";
        SlidooLeaderboard.send(target, request, state, false, 0L, 0L, new JSONArray());
    }

    public static void load(String target, String request, String uid, String name, long stars, int avatar, boolean join) {
        try {
            FirebaseUser user = FirebaseAuth.getInstance().getCurrentUser();
            if (user == null || !uid.equals(user.getUid())) {
                SlidooLeaderboard.send(target, request, "UNAUTHENTICATED", false, 0L, 0L, new JSONArray());
                return;
            }
            FirebaseFirestore db = FirebaseFirestore.getInstance();
            CollectionReference board = db.collection("starLeaderboard");
            DocumentReference mine = board.document(uid);
            db.runTransaction(transaction -> {
                DocumentSnapshot previous = transaction.get(mine);
                if (!previous.exists() && !join) {
                    return -1L;
                }
                Long oldStars = previous.getLong("stars");
                long best = Math.max(stars, oldStars == null ? 0L : oldStars);
                if (!(previous.exists() && oldStars != null && best == oldStars && name.equals(previous.getString("name")) && Long.valueOf(avatar).equals(previous.getLong("avatar")))) {
                    HashMap<String, Object> entry = new HashMap<String, Object>();
                    entry.put("name", name);
                    entry.put("stars", best);
                    entry.put("avatar", Long.valueOf(avatar));
                    transaction.set(mine, entry);
                }
                return best;
            }).addOnSuccessListener(best -> board.orderBy("stars", Query.Direction.DESCENDING).limit(15L).get(Source.SERVER).addOnSuccessListener(result -> {
                JSONArray rows = new JSONArray();
                try {
                    for (DocumentSnapshot entry : result) {
                        rows.put((Object)new JSONObject().put("name", (Object)entry.getString("name")).put("stars", (Object)entry.getLong("stars")).put("avatar", (Object)entry.getLong("avatar")).put("mine", uid.equals(entry.getId())));
                    }
                    if (best < 0L) {
                        SlidooLeaderboard.send(target, request, "ok", false, 0L, 0L, rows);
                        return;
                    }
                    board.whereGreaterThan("stars", best).count().get(AggregateSource.SERVER).addOnSuccessListener(higher -> SlidooLeaderboard.send(target, request, "ok", true, best, higher.getCount() + 1L, rows)).addOnFailureListener(error -> SlidooLeaderboard.send(target, request, "ok", true, best, 0L, rows));
                }
                catch (Exception error2) {
                    SlidooLeaderboard.fail(target, request, error2);
                }
            }).addOnFailureListener(error -> SlidooLeaderboard.fail(target, request, error))).addOnFailureListener(error -> SlidooLeaderboard.fail(target, request, error));
        }
        catch (Exception error2) {
            SlidooLeaderboard.fail(target, request, error2);
        }
    }
}
