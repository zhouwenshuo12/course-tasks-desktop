package app.lumifairy.pet;
import android.app.*;
import android.os.*;
import android.graphics.*;
import android.view.*;
import java.util.*;
import java.text.SimpleDateFormat;
import android.content.*;
import android.provider.Settings;
import android.widget.*;
import static app.lumifairy.pet.Home.*;
public class FloatPet extends Service {
 WindowManager wm;WindowManager.LayoutParams p;LinearLayout box;TextView badge; SharedPreferences prefs;
 public IBinder onBind(Intent i){return null;}
 WindowManager.LayoutParams bubble;
 final Runnable restore=this::hideSpeech;
 void hideSpeech(){
    if(badge==null)return;
    badge.removeCallbacks(restore);
    if(badge.getParent()!=null)wm.removeViewImmediate(badge);
 }
 void positionSpeech(){
    bubble.x=p.x;
    bubble.y=p.y>=bubble.height?p.y-bubble.height:p.y+box.getHeight();
 }
 void showSpeech(String message,int duration){
    if(!box.isAttachedToWindow())return;
    hideSpeech();
    positionSpeech();
    badge.setText(message);
    try{wm.addView(badge,bubble);badge.postDelayed(restore,duration);}
    catch(WindowManager.BadTokenException | SecurityException ex){stopSelf();}
 }
 public void onCreate(){
 super.onCreate();NotificationManager nm=getSystemService(NotificationManager.class);
 nm.createNotificationChannel(new NotificationChannel("pet","桌宠悬浮",NotificationManager.IMPORTANCE_LOW));
 Intent open=new Intent(this,Home.class).addFlags(Intent.FLAG_ACTIVITY_NEW_TASK);
 PendingIntent pi=PendingIntent.getActivity(this,0,open,PendingIntent.FLAG_IMMUTABLE);
 startForeground(1,new Notification.Builder(this,"pet").setSmallIcon(getApplicationInfo().icon).setContentTitle("露米正在陪你").setContentText("点此返回露米设置").setContentIntent(pi).setOngoing(true).build());
 if(!Settings.canDrawOverlays(this)){stopSelf();return;}
 prefs=getSharedPreferences("lumi",0);wm=getSystemService(WindowManager.class);box=new LinearLayout(this);box.setOrientation(1);box.setGravity(17);
 badge=new TextView(this);badge.setTextColor(Color.WHITE);badge.setTextSize(12);badge.setGravity(17);badge.setPadding(8,6,8,6);badge.setBackground(bg(this,0xe944314f));
 badge.setOnClickListener(v->{hideSpeech();startActivity(open);});
 bubble=new WindowManager.LayoutParams(dp(this,128),dp(this,39),2038,WindowManager.LayoutParams.FLAG_NOT_FOCUSABLE,PixelFormat.TRANSLUCENT);
 bubble.gravity=Gravity.TOP|Gravity.LEFT;
 Companion i=new Companion(this);box.addView(i,-1,dp(this,134));
 p=new WindowManager.LayoutParams(dp(this,128),-2,2038,WindowManager.LayoutParams.FLAG_NOT_FOCUSABLE,PixelFormat.TRANSLUCENT);p.gravity=Gravity.TOP|Gravity.LEFT;p.x=dp(this,164);p.y=dp(this,220);
 i.overlay=this;
 i.speech=msg->showSpeech(msg,2400);
 i.quota=()->{
    hideSpeech();
    if(prefs.getBoolean("official",true)){usage(this);return;}
    int n=prefs.getInt("left",-1);
    if(n<0){startActivity(open);return;}
    showSpeech("手记剩余 "+n+"%\n"+new SimpleDateFormat("MM/dd HH:mm",Locale.CHINA).format(new Date(prefs.getLong("time",0))),6000);
 };
 try{wm.addView(box,p);box.post(()->place());}catch(Exception e){stopSelf();}
 }
 void place(){if(box==null||!box.isAttachedToWindow())return;android.util.DisplayMetrics m=getResources().getDisplayMetrics();p.x=Math.max(0,Math.min(p.x,m.widthPixels-box.getWidth()));p.y=Math.max(0,Math.min(p.y,m.heightPixels-box.getHeight()-dp(this,32)));wm.updateViewLayout(box,p);if(badge.getParent()!=null){positionSpeech();wm.updateViewLayout(badge,bubble);}}
 public void onConfigurationChanged(android.content.res.Configuration c){super.onConfigurationChanged(c);place();}
 public void onDestroy(){hideSpeech();if(box!=null&&box.isAttachedToWindow())wm.removeView(box);super.onDestroy();}
}
