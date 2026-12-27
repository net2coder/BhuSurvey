using Android.Content;
using Android.Graphics;
using Android.Views;

namespace BhuSurvey.Android.UI;

/// <summary>One bounded preview bitmap; pinch and pan never rasterize the whole document.</summary>
internal sealed class PdfPageView : ImageView
{
    private readonly Matrix matrix=new();
    private readonly ScaleGestureDetector pinch;
    private Bitmap? page;
    private float zoom=1,x,y,lastX,lastY;
    public PdfPageView(Context context):base(context)
    {
        SetScaleType(ScaleType.Matrix);SetBackgroundColor(Color.White);
        ContentDescription="PDF page preview. Pinch to zoom and drag to pan.";
        pinch=new(context,new ScaleListener(this));
    }
    public void SetPage(Bitmap bitmap) {page=bitmap;SetImageBitmap(bitmap);Fit();}
    public void Fit() {zoom=1;x=y=0;Apply();}
    protected override void OnSizeChanged(int w,int h,int oldw,int oldh) {base.OnSizeChanged(w,h,oldw,oldh);Fit();}
    private void Apply()
    {
        if(page==null||Width<=0||Height<=0)return;
        float scale=Math.Min((float)Width/page.Width,(float)Height/page.Height)*zoom;
        float maxX=Math.Max(0,(page.Width*scale-Width)/2),maxY=Math.Max(0,(page.Height*scale-Height)/2);
        x=Math.Clamp(x,-maxX,maxX);y=Math.Clamp(y,-maxY,maxY);
        matrix.Reset();matrix.PostScale(scale,scale);matrix.PostTranslate((Width-page.Width*scale)/2+x,(Height-page.Height*scale)/2+y);ImageMatrix=matrix;
    }
    public override bool OnTouchEvent(MotionEvent? e)
    {
        if(e==null)return false;pinch.OnTouchEvent(e);
        if(e.ActionMasked==MotionEventActions.Down){lastX=e.GetX();lastY=e.GetY();}
        if(e.PointerCount>1||zoom>1)Parent?.RequestDisallowInterceptTouchEvent(true);
        if(e.ActionMasked==MotionEventActions.Move&&!pinch.IsInProgress&&e.PointerCount==1){x+=e.GetX()-lastX;y+=e.GetY()-lastY;Apply();}
        lastX=e.GetX();lastY=e.GetY();
        if(e.ActionMasked is MotionEventActions.Up or MotionEventActions.Cancel)Parent?.RequestDisallowInterceptTouchEvent(false);
        return true;
    }
    private sealed class ScaleListener(PdfPageView owner):ScaleGestureDetector.SimpleOnScaleGestureListener
    {
        public override bool OnScale(ScaleGestureDetector detector){owner.zoom=Math.Clamp(owner.zoom*detector.ScaleFactor,1,6);owner.Apply();return true;}
    }
    protected override void Dispose(bool disposing) {if(disposing){SetImageDrawable(null);page=null;pinch.Dispose();matrix.Dispose();}base.Dispose(disposing);}
}
