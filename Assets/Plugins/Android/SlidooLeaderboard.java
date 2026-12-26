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
import java.util.ArrayList;
import com.google.firebase.firestore.FieldPath;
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

    // Highest points, highest stars, lowest moves, lowest elapsed milliseconds.
    private static final String[] FIELDS = {"lp", "stars", "moves", "millis"};

    static int compare(long[] a, long[] b) {
        for (int i = 0; i < FIELDS.length; i++) {
            int c = Long.compare(a[i], b[i]);
            if (c != 0) return i < 2 ? c : -c;
        }
        return 0;
    }

    private static long[] values(DocumentSnapshot doc) {
        long[] score = new long[4];
        for (int i = 0; i < score.length; i++) {
            Long n = doc.getLong(FIELDS[i]);
            score[i] = n == null ? 0L : n;
        }
        return score;
    }

    private static JSONObject row(DocumentSnapshot doc) throws Exception {
        JSONObject out = new JSONObject().put("id", doc.getId()).put("name", doc.getString("name"))
                .put("avatar", doc.getLong("avatar"));
        if (doc.contains("lp")) {
            long[] score = values(doc);
            for (int i=0; i<4; i++) out.put(FIELDS[i], score[i]);
            com.google.firebase.Timestamp at = doc.getTimestamp("achievedAt");
            out.put("achieved", at.getSeconds() * 1000000L + at.getNanoseconds()/1000);
        }
        return out;
    }

    private static void publish(com.google.firebase.firestore.Transaction tx, DocumentSnapshot doc,
            String name, long[] score, long avatar) {
        boolean improved = !doc.contains("lp") || compare(score, values(doc)) > 0;
        HashMap<String,Object> entry = new HashMap<>();
        if (improved) {
            for (int i=0; i<4; i++) entry.put(FIELDS[i], score[i]);
            entry.put("achievedAt", com.google.firebase.firestore.FieldValue.serverTimestamp());
        } else if (name.equals(doc.getString("name")) && Long.valueOf(avatar).equals(doc.getLong("avatar"))) return;
        entry.put("name", name);
        entry.put("avatar", avatar);
        if (improved) tx.set(doc.getReference(), entry);
        else tx.update(doc.getReference(), entry);
    }

    private static CollectionReference weekly(FirebaseFirestore db, long monday) {
        return monday <= 0 ? null : db.collection("weeklyLeaderboards")
            .document(Long.toString(monday)).collection("starLeaderboard");
    }

    private static com.google.android.gms.tasks.Task<Boolean> submit(FirebaseFirestore db, String uid,
            String name, long[] score, int avatar, boolean join, CollectionReference week, long[] weeklyScore) {
        DocumentReference mine = db.collection("starLeaderboard").document(uid);
        return db.runTransaction(tx -> {
            DocumentSnapshot previous = tx.get(mine);
            if (!previous.exists() && !join) return false;
            DocumentSnapshot current = week == null ? null : tx.get(week.document(uid));
            String player = name == null ? previous.getString("name") : name;
            long icon = name == null ? previous.getLong("avatar") : avatar;
            publish(tx, previous, player, score, icon);
            if (current != null && weeklyScore[0] > 0) publish(tx, current, player, weeklyScore, icon);
            return true;
        });
    }

    // No automatic enrollment. A failed upload is retried when the board is opened.
    public static void sync(String uid, long[] score, long monday, long[] weeklyScore) {
        FirebaseUser user = FirebaseAuth.getInstance().getCurrentUser();
        if (user == null || !uid.equals(user.getUid())) return;
        FirebaseFirestore db = FirebaseFirestore.getInstance();
        submit(db, uid, null, score, 0, false, weekly(db,monday), weeklyScore)
            .addOnFailureListener(e -> android.util.Log.w("Slidoo", "LP sync pending", e));
    }

    // The service derives the account from Firebase Auth. Never send a client-supplied payout.
    public static void league(String target, String request, String uid, String action, long week) {
        FirebaseUser user = FirebaseAuth.getInstance().getCurrentUser();
        if (user == null || !uid.equals(user.getUid())) {
            leagueReply(target, request, null);
            return;
        }
        String project = com.google.firebase.FirebaseApp.getInstance().getOptions().getProjectId();
        user.getIdToken(false).addOnCompleteListener(task -> {
            if (!task.isSuccessful()) { leagueReply(target, request, null); return; }
            new Thread(() -> {
                java.net.HttpURLConnection conn = null;
                JSONObject reply = null;
                try {
                    java.net.URL url = new java.net.URL("https://us-central1-" + project + ".cloudfunctions.net/league");
                    conn = (java.net.HttpURLConnection)url.openConnection();
                    conn.setInstanceFollowRedirects(false);
                    conn.setConnectTimeout(10000);
                    conn.setReadTimeout(25000);
                    conn.setRequestMethod("POST");
                    conn.setDoOutput(true);
                    conn.setRequestProperty("Content-Type","application/json");
                    conn.setRequestProperty("Authorization","Bearer " + task.getResult().getToken());
                    try (java.io.OutputStream out=conn.getOutputStream()) {
                        out.write(new JSONObject().put("action",action).put("week",week).toString().getBytes("UTF-8"));
                    }
                    if (conn.getResponseCode()==200) {
                        try (java.io.BufferedReader reader=new java.io.BufferedReader(
                                new java.io.InputStreamReader(conn.getInputStream(),"UTF-8"))) {
                            StringBuilder body=new StringBuilder();
                            String line;
                            while ((line=reader.readLine())!=null) body.append(line);
                            reply=new JSONObject(body.toString());
                        }
                    }
                } catch(Exception e) { android.util.Log.w("Slidoo","League unavailable"); }
                finally { if (conn!=null) conn.disconnect(); }
                leagueReply(target,request,reply);
            },"SlidooLeague").start();
        });
    }

    private static void leagueReply(String target,String request,JSONObject response) {
        try {
            if (response==null) response=new JSONObject().put("state","unavailable");
            UnityPlayer.UnitySendMessage(target,"OnLeagueReply",response.put("request",request).toString());
        } catch (Exception e) { android.util.Log.w("Slidoo","League response unavailable"); }
    }

    public static void shareCode(String code) {
        android.app.Activity activity = UnityPlayer.currentActivity;
        android.content.Intent intent = new android.content.Intent(android.content.Intent.ACTION_SEND);
        intent.setType("text/plain");
        intent.putExtra(android.content.Intent.EXTRA_TEXT, "Add me in Slidoo! My friend code is " + code
                + "\nhttps://play.google.com/store/apps/details?id=" + activity.getPackageName());
        activity.runOnUiThread(() -> activity.startActivity(android.content.Intent.createChooser(intent, "Share friend code")));
    }

    // All changes use the caller's own link as the transaction precondition.
    // Rules require the matching write in the other player's private list.
    public static void social(String target, String request, String uid, String action, String value) {
        FirebaseUser user = FirebaseAuth.getInstance().getCurrentUser();
        if (user == null || !uid.equals(user.getUid())) {
            send(target, request, "UNAUTHENTICATED", false, 0, 0, new JSONArray());
            return;
        }
        FirebaseFirestore db = FirebaseFirestore.getInstance();
        CollectionReference players = db.collection("socialPlayers");
        CollectionReference codes = db.collection("friendCodes");
        DocumentReference me = players.document(uid);
        CollectionReference links = me.collection("links");
        db.runTransaction(tx -> {
            if ("list".equals(action)) {
                DocumentSnapshot profile = tx.get(me);
                if (profile.exists()) return profile.getString("code");
                String code = java.util.UUID.randomUUID().toString().substring(0,11).replace("-","").toUpperCase(java.util.Locale.ROOT);
                DocumentReference reservation = codes.document(code);
                if (tx.get(reservation).exists()) return "RETRY";
                tx.set(reservation, java.util.Collections.singletonMap("uid", uid));
                tx.set(me, java.util.Collections.singletonMap("code", code));
                return code;
            }
            String peer = value;
            if ("code".equals(action)) {
                if (!value.matches("[A-F0-9]{10}")) return "INVALID";
                peer = tx.get(codes.document(value)).getString("uid");
            }
            if (peer == null || peer.isEmpty()) return "INVALID";
            if (peer.equals(uid)) return "SELF";
            DocumentReference mine = links.document(peer);
            DocumentReference theirs = players.document(peer).collection("links").document(uid);
            String status = tx.get(mine).getString("status");
            if ("code".equals(action) || "invite".equals(action)) {
                if (status != null) return "EXISTS";
                tx.set(mine, java.util.Collections.singletonMap("status", "sent"));
                tx.set(theirs, java.util.Collections.singletonMap("status", "incoming"));
            } else if ("accept".equals(action) && "incoming".equals(status)) {
                tx.update(mine, "status", "accepted");
                tx.update(theirs, "status", "accepted");
            } else if (("reject".equals(action) && "incoming".equals(status))
                    || ("cancel".equals(action) && "sent".equals(status))
                    || ("remove".equals(action) && "accepted".equals(status))) {
                tx.delete(mine);
                tx.delete(theirs);
            } else return "STALE";
            return "DONE";
        }).addOnSuccessListener(result -> {
            if (!"list".equals(action) || "RETRY".equals(result)) {
                send(target, request, result, false, 0, 0, new JSONArray());
                return;
            }
            links.get(Source.SERVER).addOnSuccessListener(snapshot -> {
                ArrayList<com.google.android.gms.tasks.Task<DocumentSnapshot>> reads = new ArrayList<>();
                HashMap<String,String> states = new HashMap<>();
                for (DocumentSnapshot link : snapshot) {
                    states.put(link.getId(), link.getString("status"));
                    reads.add(db.collection("starLeaderboard").document(link.getId()).get(Source.SERVER));
                }
                com.google.android.gms.tasks.Tasks.whenAll(reads).addOnSuccessListener(ignored -> {
                    try {
                        JSONArray contacts = new JSONArray();
                        for (com.google.android.gms.tasks.Task<DocumentSnapshot> read : reads) {
                            DocumentSnapshot d = read.getResult();
                            if (d.exists()) contacts.put(row(d).put("status",states.get(d.getId())));
                        }
                        JSONObject reply = new JSONObject().put("request", request).put("state","CONTACTS")
                                .put("code",result).put("rows",contacts);
                        UnityPlayer.UnitySendMessage(target, "OnLeaderboardResult", reply.toString());
                    } catch (Exception e) { fail(target,request,e); }
                }).addOnFailureListener(e -> fail(target,request,e));
            }).addOnFailureListener(e -> fail(target,request,e));
        }).addOnFailureListener(e -> fail(target,request,e));
    }

    public static void load(String target, String request, String uid, String name, long[] score,
            int avatar, boolean join, String tab, long monday, long[] weeklyScore) {
        try {
            FirebaseUser user = FirebaseAuth.getInstance().getCurrentUser();
            if (user == null || !uid.equals(user.getUid())) {
                send(target, request, "UNAUTHENTICATED", false, 0, 0, new JSONArray());
                return;
            }
            FirebaseFirestore db = FirebaseFirestore.getInstance();
            CollectionReference week = weekly(db, monday);
            boolean friends = "Friends".equals(tab);
            CollectionReference selected = "Weekly".equals(tab) ? week : db.collection("starLeaderboard");
            if (selected == null) throw new IllegalArgumentException("Missing server week");
            Query ordered = selected.orderBy("lp", Query.Direction.DESCENDING)
                .orderBy("stars", Query.Direction.DESCENDING).orderBy("moves")
                .orderBy("millis").orderBy("achievedAt");
            Query top = friends ? selected.whereEqualTo(FieldPath.documentId(), uid) : ordered.limit(TOP_COUNT);
            submit(db,uid,name,score,avatar,join,week,weeklyScore).addOnSuccessListener(joined ->
                top.get(Source.SERVER).addOnSuccessListener(result -> {
                    try {
                        JSONArray rows = new JSONArray();
                        for (DocumentSnapshot d : result)
                            rows.put(row(d).put("mine",uid.equals(d.getId())));
                        if (!joined) {
                            send(target,request,"ok",false,0,0,rows);
                            return;
                        }
                        selected.document(uid).get(Source.SERVER).addOnSuccessListener(mine -> {
                            if (!mine.exists() || !mine.contains("lp")) {
                                send(target,request,"ok",true,0,0,rows);
                                return;
                            }
                            long[] v = values(mine);
                            if (friends) {
                                send(target,request,"ok",true,v[0],1,rows);
                                return;
                            }
                            // A field cursor excludes all exact ties, including those outside the top 15.
                            ordered.endBefore(v[0],v[1],v[2],v[3],mine.getTimestamp("achievedAt"))
                                .count().get(AggregateSource.SERVER)
                                .addOnSuccessListener(higher -> send(target,request,"ok",true,v[0],higher.getCount()+1,rows))
                                .addOnFailureListener(e -> fail(target,request,e));
                        }).addOnFailureListener(e -> fail(target,request,e));
                    } catch (Exception e) { fail(target,request,e); }
                }).addOnFailureListener(e -> fail(target,request,e))
            ).addOnFailureListener(e -> fail(target,request,e));
        } catch (Exception e) { fail(target,request,e); }
    }
}
