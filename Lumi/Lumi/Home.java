package app.lumifairy.pet;
import android.app.*;
import android.os.*;
import android.graphics.*;
import android.graphics.drawable.*;
import android.view.*;
import android.content.*;
import android.provider.Settings;
import android.net.Uri;
import android.widget.*;

import java.util.*;
import java.text.SimpleDateFormat;
public class Home extends Activity {
 SharedPreferences pref;
 TextView gauge,speech;
 ProgressBar bar;
 Button start;
 boolean pending;
 static final String URL="https://chatgpt.com/codex/settings/usage";
 static int dp(Context c,int n){return Math.round(n*c.getResources().getDisplayMetrics().density);}
 static GradientDrawable bg(Context c,int color){GradientDrawable g=new GradientDrawable();g.setCornerRadius(dp(c,22));g.setColor(color);return g;}
 int d(int n){return dp(this,n);}
 LinearLayout col(LinearLayout parent){LinearLayout l=new LinearLayout(this);l.setOrientation(1);l.setGravity(17);if(parent!=null)parent.addView(l,-1,-2);return l;}
 TextView label(LinearLayout l,String text,int size){TextView t=new TextView(this);t.setText(text);t.setTextSize(size);t.setGravity(17);t.setTextColor(0xff483653);t.setPadding(d(8),d(5),d(8),d(5));l.addView(t,-1,-2);return t;}
 Button button(LinearLayout l,String title,boolean dark,View.OnClickListener click){Button b=new Button(this);b.setAllCaps(false);b.setText(title);b.setTextSize(15);b.setTextColor(dark?Color.WHITE:0xff563b78);b.setBackground(bg(this,dark?0xff503763:0xffefe6fa));b.setOnClickListener(click);LinearLayout.LayoutParams p=new LinearLayout.LayoutParams(-1,-2);p.topMargin=d(8);l.addView(b,p);return b;}
 static void usage(Context c){
    try{c.startActivity(new Intent(Intent.ACTION_VIEW,Uri.parse(URL)).addFlags(Intent.FLAG_ACTIVITY_NEW_TASK));}
    catch(Exception e){Toast.makeText(c,"请打开 ChatGPT → 设置 → 用量",Toast.LENGTH_LONG).show();}
 }
 public void onCreate(Bundle s){
 super.onCreate(s);pref=getSharedPreferences("lumi",0);
 getWindow().setStatusBarColor(0xff493559);
 ScrollView root=new ScrollView(this);root.setFillViewport(true);root.setBackground(new GradientDrawable(GradientDrawable.Orientation.TOP_BOTTOM,new int[]{0xfffff4df,0xfff2eaff}));
 LinearLayout l=col(null);l.setPadding(d(22),d(36),d(22),d(44));root.addView(l,-1,-2);setContentView(root);
 label(l,"✦   露米  ·  LUMI   ✦",21).setTypeface(Typeface.DEFAULT_BOLD);
 Companion i=new Companion(this);l.addView(i,d(185),d(195));speech=label(l,"来陪我玩一会儿吧！",15);
 i.speech=speech::setText; i.quota=()->{if(pref.getBoolean("official",true))usage(this);else{refresh();speech.setText(gauge.getText());}};
 LinearLayout tricks=new LinearLayout(this);tricks.setGravity(17);l.addView(tricks,-1,-2);
 Button water=button(tricks,"喝口水",false,v->i.demo(7));
 Button walk=button(tricks,"散散步",false,v->i.demo(8));
 Button feed=button(tricks,"喂饼干",false,v->i.demo(12));
 for(Button b:new Button[]{water,walk,feed}){LinearLayout.LayoutParams params=new LinearLayout.LayoutParams(0,-2,1f);params.setMargins(d(4),0,d(4),d(10));b.setLayoutParams(params);}
 LinearLayout card=col(l);card.setBackground(bg(this,0xeeffffff));card.setPadding(d(14),d(10),d(14),d(14));
 label(card,"ChatGPT  /  Codex",17).setTypeface(Typeface.DEFAULT_BOLD);
 gauge=label(card,"",14);bar=new ProgressBar(this,null,android.R.attr.progressBarStyleHorizontal);bar.setMax(100);bar.setProgressTintList(android.content.res.ColorStateList.valueOf(0xff9662bf));card.addView(bar,-1,d(12));
 button(card,"打开 ChatGPT 官方用量页 ↗",true,v->usage(this));
 CheckBox official=new CheckBox(this);official.setText("双击露米打开官方用量页");official.setChecked(pref.getBoolean("official",true));
 official.setOnCheckedChangeListener((b,on)->pref.edit().putBoolean("official",on).apply());card.addView(official);
 label(card,"使用浏览器登录的账号。关闭后双击查看本机手记，手记不会自动同步。",12);
 button(card,"手动记录剩余比例",false,v->record());
 start=button(l,"开启悬浮桌宠",true,v->{if(Settings.canDrawOverlays(this))launch();else{try{pending=true;startActivity(new Intent(Settings.ACTION_MANAGE_OVERLAY_PERMISSION,Uri.parse("package:"+getPackageName())));}catch(Exception e){pending=false;speech.setText("请在系统设置中允许显示在其他应用上层");}}});
 button(l,"收起桌宠",false,v->{stopService(new Intent(this,FloatPet.class));speech.setText("晚安，下次见 ♡");});
 label(l,"单击互动，双击查额度，拖动换位置\n长按悬浮角色约 1 秒关闭，点通知返回设置",13);
 }
 void record(){EditText e=new EditText(this);e.setHint("0 到 100 的整数");e.setInputType(2);
 new AlertDialog.Builder(this).setTitle("记录剩余百分比（仅本机）").setView(e).setPositiveButton("保存",(a,b)->{try{int n=Integer.parseInt(e.getText().toString());if(n>100||n<0)throw new Exception();pref.edit().putInt("left",n).putLong("time",System.currentTimeMillis()).apply();refresh();}catch(Exception ex){speech.setText("请输入 0 到 100 的整数");}}).setNegativeButton("取消",null).setNeutralButton("清除",(a,b)->{pref.edit().remove("left").remove("time").apply();refresh();}).show();}
 void launch(){try{startForegroundService(new Intent(this,FloatPet.class));speech.setText("露米出发啦，按主页键回桌面吧");}catch(Exception e){speech.setText("系统限制了悬浮服务");}}
 void refresh(){int n=pref.getInt("left",-1);bar.setVisibility(n<0?8:0);bar.setProgress(Math.max(n,0));gauge.setText(n<0?"尚未记录 · 以官方页面为准":"手记剩余 "+n+"%  ·  "+new SimpleDateFormat("MM/dd HH:mm",Locale.CHINA).format(new Date(pref.getLong("time",0))));start.setText(Settings.canDrawOverlays(this)?"开启悬浮桌宠":"允许悬浮并开启桌宠");}
 protected void onResume(){super.onResume();refresh();if(pending){pending=false;if(Settings.canDrawOverlays(this))launch();}}
}
