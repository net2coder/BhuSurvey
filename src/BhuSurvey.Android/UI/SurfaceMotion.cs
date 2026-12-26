using Android.Animation;
using Android.Views;
using Android.Views.Animations;

namespace BhuSurvey.Android;

public partial class MainActivity
{
    private Action? finishPageMotion;
    private bool closingPage;
    private static bool MotionEnabled => ValueAnimator.AreAnimatorsEnabled();

    // Finish cancelled transitions as well as completed ones. No detached page can
    // retain an animation callback, and a second navigation starts from a stable state.
    private void CompletePageMotion()
    {
        var finish=finishPageMotion; finishPageMotion=null; finish?.Invoke();
    }
    private void AnimatePage(View page,bool entering,Action completed)
    {
        bool finished=false;
        void Finish()
        {
            if(finished) return;
            finished=true; finishPageMotion=null;
            page.Animate()!.WithEndAction(null); page.Animate()!.Cancel();
            page.Alpha=1; page.TranslationX=page.TranslationY=0;
            completed();
        }
        finishPageMotion=Finish;
        if(!MotionEnabled) { Finish(); return; }
        page.Alpha=entering?0:1; page.TranslationX=entering?Dp(24):0;
        page.Animate()!.Alpha(entering?1:0)!.TranslationX(entering?0:Dp(24))!
            .SetDuration(entering?280:180)!
            .SetInterpolator(entering?new PathInterpolator(.2f,0,0,1):new PathInterpolator(.3f,0,1,1))!
            .WithEndAction(new Java.Lang.Runnable(Finish))!.Start();
    }
    private void Reveal(View view)
    {
        view.Animate()!.Cancel(); view.Visibility=ViewStates.Visible;
        view.Alpha=1; view.TranslationX=view.TranslationY=0;
        if(!MotionEnabled) return;
        view.Alpha=0; view.TranslationY=Dp(12);
        view.Animate()!.Alpha(1)!.TranslationY(0)!.SetDuration(theme.IsDark?220:240)!
            .SetInterpolator(new PathInterpolator(.2f,0,0,1))!.Start();
    }
}
