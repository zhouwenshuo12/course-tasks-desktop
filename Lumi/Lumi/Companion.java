package app.lumifairy.pet;

import android.animation.*;
import android.content.Context;
import android.graphics.*;
import android.view.*;
import android.widget.ImageView;
import java.util.Random;
import static app.lumifairy.pet.Home.dp;

class Companion extends ImageView {
    interface Speech { void show(String message); }
    Speech speech;
    Runnable quota;
    final Random rng = new Random();
    final Paint ink = new Paint(Paint.ANTI_ALIAS_FLAG);
    ObjectAnimator floatLoop;
    ValueAnimator action;
    boolean waiting, second, dragging, running;
    float x,y,phase;
    int lastTap=-1,lastIdle=-1,kind=-1;
    FloatPet overlay;
    int left,top;
    final String[] lines={"接好，送你一颗星！","喜欢这样摸摸 ♡","一、二，跟我跳！","嘘，听见铃声了吗？","一起喝口水吧～","陪我走两步 ♡"};
    final String[] symbols={"✦","♥","♫","♪","✦","z","♫"};

    final Bitmap[] frames=new Bitmap[24];
    final int[] steps={10,11,6,9,7,8};
    int current=-1,origin,distance;
    boolean closed;
    void load(String name,int offset)throws java.io.IOException{
        try(java.io.InputStream stream=getContext().getAssets().open(name)){
            BitmapFactory.Options opts=new BitmapFactory.Options();
            opts.inSampleSize=2;
            Bitmap sheet=BitmapFactory.decodeStream(stream,null,opts);
            int n=sheet.getWidth()/3;
            for(int j=0;j<6;j++)frames[offset+j]=Bitmap.createBitmap(sheet,j%3*n,j/3*n,n,n);
        }
    }
    void pose(int n){
        if(current!=n&&frames[n]!=null){current=n;setImageBitmap(frames[n]);}
    }
    final Runnable blink=new Runnable(){
        public void run(){
            if(!running)return;
            closed=!closed;
            if(kind<0)pose(closed?1:0);
            postDelayed(this,closed?145:2600+rng.nextInt(3400));
        }
    };
    void demo(int id){removeCallbacks(tap);waiting=false;play(id);schedule();}
    void route(){
        if(overlay==null)return;
        origin=overlay.p.x;
        int right=getResources().getDisplayMetrics().widthPixels-overlay.box.getWidth()-origin;
        int max=dp(getContext(),112);
        distance=right>origin?Math.min(max,right):-Math.min(max,origin);
    }
    Companion(Context c) {
        super(c);
        setContentDescription("露米，单击互动，双击查看额度");
        try{load("poses.png",0);load("walk.png",6);load("moods.png",12);load("details.png",18);pose(0);}
        catch(Exception ignored){setImageResource(c.getApplicationInfo().icon);}
        setPadding(dp(c,5),dp(c,14),dp(c,5),dp(c,4));
        ink.setTextAlign(Paint.Align.CENTER);
        floatLoop=ObjectAnimator.ofFloat(this,"translationY",0,-dp(c,4));
        floatLoop.setDuration(1800);floatLoop.setRepeatCount(-1);floatLoop.setRepeatMode(ValueAnimator.REVERSE);
        setOnClickListener(v->{
            lastTap=pick(lastTap,6);
            play(lastTap<4?lastTap:lastTap+3);speech.show(lines[lastTap]);schedule();
        });
    }
    int pick(int old,int count){return old<0?rng.nextInt(count):(old+1+rng.nextInt(count-1))%count;}
    final Runnable tap=()->{waiting=false;performClick();};
    long touched;
    final String[] idleLines={"星星去哪啦？","哈啊……好困。","跳支舞吧！","咕嘟，喝口水。","去旁边逛逛。","摸摸龙角～","伸个懒腰！","梳梳尾巴。"};
    final Runnable idle=new Runnable(){
        public void run(){
            if(android.os.SystemClock.uptimeMillis()-touched>=180000){
                stopAction();kind=14;pose(17);speech.show("Zzz …");return;
            }
            lastIdle=pick(lastIdle,idleLines.length);
            play(4+lastIdle);speech.show(idleLines[lastIdle]);
            postDelayed(this,18000+rng.nextInt(13000));
        }
    };
    void schedule(){
        removeCallbacks(idle);
        touched=android.os.SystemClock.uptimeMillis();
        if(running)postDelayed(idle,31000+rng.nextInt(5000));
    }
    void stopAction(){
        if(action!=null)action.cancel();
        kind=-1;pose(0);setRotation(0);setTranslationX(0);setScaleX(1);setScaleY(1);invalidate();
    }
    void play(int id){
        stopAction();kind=id;phase=0;
        action=ValueAnimator.ofFloat(0,1);
        if(id==8)route();
        action.setDuration(id==8?2400:id==7?3550:id==5?4200:id>=4?2600:1050);
        action.setInterpolator(new android.view.animation.LinearInterpolator());
        action.addUpdateListener(a->{
            phase=(float)a.getAnimatedValue();
            if(phase>=1){kind=-1;pose(0);setRotation(0);setScaleX(1);setScaleY(1);setTranslationX(0);invalidate();return;}
            if(id>=9){
                pose(id==9?13:id==10?16:id==11?22:id==12?(phase<.36f?20:21):14);
                setRotation((float)(3*Math.sin(phase*2*Math.PI)));
                return;
            }
            if(id==8){
                float f=Math.min(1,phase*1.10f);
                pose(f==1?10:steps[(int)(f*18)%6]);
                if(overlay!=null){
                    setScaleX(distance<0?-1:1);
                    int next=origin+Math.round(distance*f);
                    if(overlay.p.x!=next){overlay.p.x=next;overlay.place();}
                }else setTranslationX(getWidth()*.065f*(float)Math.sin(phase*Math.PI));
                return;
            }
            if(id==7){
                boolean sip=phase>.19f&&phase<.48f||phase>.56f&&phase<.83f;
                pose(sip?5:2);
                setRotation((float)(-2*Math.sin(phase*Math.PI)));
                setScaleY(1+.012f*(float)Math.sin(phase*6*Math.PI));
                return;
            }
            if(id==5||id==1)pose(phase>.12f&&phase<.87f?(id==5?15:14):0);
            double t=phase*Math.PI;
            float envelope=(float)Math.sin(t), swing=envelope*(float)Math.sin(4*t);
            float arc=envelope*(float)Math.cos(2*t);
            float lift=0,angle=0,side=0;
            switch(id){
                case 0:lift=envelope;angle=9*swing;break;
                case 1:angle=-10*envelope+3*swing;lift=-.35f*envelope;break;
                case 2:lift=(float)Math.abs(Math.sin(2*t));angle=6*swing;break;
                case 3:angle=11*swing;side=4*swing;break;
                case 4:side=5*arc;angle=9*arc;lift=.55f*envelope;break;
                case 5:angle=8*envelope;lift=-.55f*envelope;break;
                case 6:angle=6*swing;side=4*swing;lift=.4f*Math.abs(swing);break;
            }
            setRotation(angle);setTranslationX(getWidth()*side/100);
            setScaleX(1-.035f*lift);setScaleY(1+.055f*lift);
            invalidate();
        });
        action.start();
    }
    protected void onDraw(Canvas c){
        c.save();
        if(kind==0||kind==2||kind==4)c.translate(0,(float)(-getHeight()*.045*Math.abs(Math.sin(phase*Math.PI*(kind==2?2:1)))));
        super.onDraw(c);c.restore();
        if(kind<0||kind>=7||phase>=1)return;
        float w=getWidth(),h=getHeight();
        for(int k=0;k<3;k++){
            float u=(phase-k*.085f)/.83f;
            if(u<=0||u>=1)continue;
            float px=kind==4?.5f+.38f*(float)Math.cos(2*Math.PI*u):k==1?.15f:.83f;
            float py=kind==4?.25f-.14f*(float)Math.sin(Math.PI*u):.57f-.44f*u;
            ink.setTextSize(w*(k==0?.155f:.092f));
            ink.setColor(kind==1?0xffff568e:kind==5?0xff9972cf:0xffffb82e);
            ink.setAlpha((int)(255*Math.sin(Math.PI*u)));
            c.drawText(symbols[kind],px*w,py*h,ink);
        }
    }
    static final int HOLD_MS=900;
    boolean consumed;
    final Runnable closeOnHold=()->{
        if(overlay==null||!running||dragging||consumed)return;
        consumed=true;
        waiting=second=false;
        removeCallbacks(tap);
        performHapticFeedback(HapticFeedbackConstants.LONG_PRESS);
        overlay.hideSpeech();
        overlay.stopSelf();
    };
    public boolean onTouchEvent(MotionEvent e){
        if(e.getActionMasked()!=MotionEvent.ACTION_DOWN&&consumed)return true;
        float dx=e.getRawX()-x,dy=e.getRawY()-y;
        switch(e.getActionMasked()){
            case MotionEvent.ACTION_DOWN:
                removeCallbacks(idle);removeCallbacks(tap);second=waiting;waiting=false;
                setAlpha(.85f);stopAction();x=e.getRawX();y=e.getRawY();dragging=false;
                consumed=false;removeCallbacks(closeOnHold);
                if(overlay!=null){
                    left=overlay.p.x;top=overlay.p.y;
                    overlay.hideSpeech();
                    postDelayed(closeOnHold,HOLD_MS);
                }
                break;
            case MotionEvent.ACTION_POINTER_DOWN:
                removeCallbacks(closeOnHold);consumed=true;
                stopAction();setAlpha(1f);schedule();break;
            case MotionEvent.ACTION_MOVE:
                if(dragging||Math.hypot(dx,dy)>ViewConfiguration.get(getContext()).getScaledTouchSlop()){
                    removeCallbacks(closeOnHold);dragging=true;setAlpha(1f);if(overlay!=null){kind=15;pose(12);}
                    if(overlay!=null){overlay.p.x=left+(int)dx;overlay.p.y=top+(int)dy;overlay.place();}
                }
                break;
            case MotionEvent.ACTION_UP:
                removeCallbacks(closeOnHold);
                setAlpha(1f);
                if(dragging&&overlay!=null){
                    stopAction();
                    ObjectAnimator land=ObjectAnimator.ofFloat(this,"scaleY",1.03f,.93f,1.025f,1);
                    land.setDuration(420);land.start();
                }
                if(!dragging){
                    if(second)quota.run();
                    else{waiting=true;postDelayed(tap,ViewConfiguration.getDoubleTapTimeout());}
                }
                schedule();break;
            case MotionEvent.ACTION_CANCEL:removeCallbacks(closeOnHold);stopAction();setAlpha(1f);schedule();break;
        }
        return true;
    }
    void active(boolean on){
        if(on==running)return;
        running=on;
        if(on){floatLoop.start();postDelayed(blink,2300);schedule();}
        else{removeCallbacks(closeOnHold);removeCallbacks(blink);closed=false;setAlpha(1f);removeCallbacks(tap);waiting=false;removeCallbacks(idle);floatLoop.cancel();stopAction();}
    }
    protected void onWindowVisibilityChanged(int v){super.onWindowVisibilityChanged(v);if(floatLoop!=null)active(v==VISIBLE&&isAttachedToWindow());}
    protected void onAttachedToWindow(){super.onAttachedToWindow();active(getWindowVisibility()==VISIBLE);}
    protected void onDetachedFromWindow(){active(false);super.onDetachedFromWindow();}
}
