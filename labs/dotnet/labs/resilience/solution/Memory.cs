// lab:begin Write Memory.BuildSafeGetPipeline(time) returning a ResiliencePipeline<HttpResponseMessage> with an outer 10s timeout, 2 retries (1s delay) on HttpRequestException/TimeoutRejectedException/5xx/429, and an inner 3s timeout.
using Polly;
using Polly.Retry;
using Polly.Timeout;

public static class Memory
{
    public static ResiliencePipeline<HttpResponseMessage> BuildSafeGetPipeline(TimeProvider time) =>
        new ResiliencePipelineBuilder<HttpResponseMessage> { TimeProvider = time }
            .AddTimeout(TimeSpan.FromSeconds(10))
            .AddRetry(new RetryStrategyOptions<HttpResponseMessage>
            {
                MaxRetryAttempts = 2,
                Delay = TimeSpan.FromSeconds(1),
                ShouldHandle = new PredicateBuilder<HttpResponseMessage>()
                    .Handle<HttpRequestException>()
                    .Handle<TimeoutRejectedException>()
                    .HandleResult(r => (int)r.StatusCode is 429 or >= 500)
            })
            .AddTimeout(TimeSpan.FromSeconds(3))
            .Build();
}
// lab:end
