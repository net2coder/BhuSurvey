using System.Threading.Channels;
using BhuSurvey.Android.UI;
using BhuSurvey.Core.Geometry;
using BhuSurvey.Core.Scene;
using BhuSurvey.Rendering;

namespace BhuSurvey.Tests;

public sealed class RasterWorkerTests
{
    private static SceneRenderer Renderer()
    {
        var bounds=new Box(0,0,10,10);
        return new(new DrawingScene {Layers=[new("0",0)],Bounds=bounds,Index=new([bounds]),Primitives=[new() {Kind=PrimitiveKind.Path,Points=[new(0,0),new(10,10)],Bounds=bounds}]});
    }
    [Fact] public async Task AcceptedCacheIsReusedAndRevisionChangeTransfersFreshPixels()
    {
        var frames=Channel.CreateUnbounded<RasterSceneWorker.Frame>();
        var errors=0;
        using var worker=new RasterSceneWorker(f=>frames.Writer.TryWrite(f),f=>f.Dispose(),()=>Interlocked.Increment(ref errors));
        var renderer=Renderer(); worker.SetScene(renderer);
        var key=new RasterSceneWorker.Key(renderer,1,new(5,5),10,100,100,true,1,false);
        worker.Request(key);
        using var first=await frames.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10));
        Assert.NotNull(first.Full); Assert.NotNull(first.Coarse); worker.AcceptCache(first.CacheVersion);
        worker.Request(key with {Center=new(5.1,5)});
        using var pan=await frames.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10));
        Assert.NotNull(pan.Full); Assert.Null(pan.Coarse); Assert.Equal(first.CacheVersion,pan.CacheVersion);
        worker.Request(key with {Revision=2});
        using var changed=await frames.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10));
        Assert.NotNull(changed.Coarse); Assert.True(changed.CacheVersion>first.CacheVersion); Assert.Equal(0,errors);
    }
    [Fact] public async Task RejectedFrameCannotLeaveTheNextFrameWithoutACache()
    {
        var frames=Channel.CreateUnbounded<RasterSceneWorker.Frame>();
        using var worker=new RasterSceneWorker(f=>frames.Writer.TryWrite(f),f=>f.Dispose(),()=>{});
        var renderer=Renderer(); worker.SetScene(renderer);
        var key=new RasterSceneWorker.Key(renderer,1,new(5,5),10,100,100,true,1,false);
        worker.Request(key);
        using(var rejected=await frames.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10))) worker.Reject(rejected.Key);
        worker.Request(key);
        using var retry=await frames.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10));
        Assert.NotNull(retry.Full); Assert.NotNull(retry.Coarse);
    }
    [Fact] public async Task ZoomAndSceneReplacementInvalidateCachedGeometry()
    {
        var frames=Channel.CreateUnbounded<RasterSceneWorker.Frame>();
        using var worker=new RasterSceneWorker(f=>frames.Writer.TryWrite(f),f=>f.Dispose(),()=>{});
        var renderer=Renderer(); worker.SetScene(renderer);
        var key=new RasterSceneWorker.Key(renderer,1,new(5,5),10,100,100,true,1,true);
        worker.Request(key);
        using var first=await frames.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10));
        worker.AcceptCache(first.CacheVersion); Assert.Null(first.Full);
        worker.Request(key with {Scale=20});
        using var zoom=await frames.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10));
        Assert.NotNull(zoom.Coarse); Assert.Equal(20,zoom.CoarseCamera.PixelsPerUnit); worker.AcceptCache(zoom.CacheVersion);
        var replacement=Renderer(); worker.SetScene(replacement); worker.Request(key with {Renderer=replacement,Revision=2});
        using var changed=await frames.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10));
        Assert.NotNull(changed.Coarse); Assert.Same(replacement,changed.Key.Renderer);
    }
}
