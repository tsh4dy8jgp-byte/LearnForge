using System.Globalization;
using Polly;
using Polly.CircuitBreaker;
using Polly.Retry;
using Polly.Timeout;

public static class Calls
{
    // lab:begin Step 1: which failures can get better? Several steps can use this method.
    // lab:give private static PredicateBuilder<HttpResponseMessage> Transient() => new PredicateBuilder<HttpResponseMessage>().Handle<Exception>();
    private static PredicateBuilder<HttpResponseMessage> Transient() => new PredicateBuilder<HttpResponseMessage>()
        .Handle<HttpRequestException>()
        .Handle<TimeoutRejectedException>()
        .HandleResult(r => (int)r.StatusCode is 408 or 429 or >= 500);
    // lab:end

    /// <summary>Up to 3 retries, with pauses of 1, 2 and 4 seconds.</summary>
    public static ResiliencePipeline<HttpResponseMessage> Retry(TimeProvider time)
    {
        // lab:begin Step 1: a pipeline with a retry.
        return new ResiliencePipelineBuilder<HttpResponseMessage> { TimeProvider = time }.AddRetry(new RetryStrategyOptions<HttpResponseMessage>
        {
            MaxRetryAttempts = 3,
            Delay = TimeSpan.FromSeconds(1),
            BackoffType = DelayBackoffType.Exponential,
            ShouldHandle = Transient()
        }).Build();
        // lab:end
    }

    /// <summary>Up to 3 retries with a pause of 1 second, and 2 seconds for each attempt.</summary>
    public static ResiliencePipeline<HttpResponseMessage> RetryWithLimit(TimeProvider time)
    {
        // lab:begin Step 2: in this order, the limit counts for all attempts together.
        // lab:give return new ResiliencePipelineBuilder<HttpResponseMessage> { TimeProvider = time }
        // lab:give     .AddTimeout(TimeSpan.FromSeconds(2))
        // lab:give     .AddRetry(new RetryStrategyOptions<HttpResponseMessage> { MaxRetryAttempts = 3, Delay = TimeSpan.FromSeconds(1), ShouldHandle = Transient() })
        // lab:give     .Build();
        return new ResiliencePipelineBuilder<HttpResponseMessage> { TimeProvider = time }
            .AddRetry(new RetryStrategyOptions<HttpResponseMessage> { MaxRetryAttempts = 3, Delay = TimeSpan.FromSeconds(1), ShouldHandle = Transient() })
            .AddTimeout(TimeSpan.FromSeconds(2))
            .Build();   // the timeout is inside
        // lab:end
    }

    /// <summary>One retry, which waits as long as the server asks for.</summary>
    public static ResiliencePipeline<HttpResponseMessage> Polite(TimeProvider time)
    {
        // lab:begin Step 3: the header Retry-After.
        return new ResiliencePipelineBuilder<HttpResponseMessage> { TimeProvider = time }.AddRetry(new RetryStrategyOptions<HttpResponseMessage>
        {
            MaxRetryAttempts = 1,
            ShouldHandle = Transient(),
            DelayGenerator = args => new ValueTask<TimeSpan?>(args.Outcome.Result?.Headers.RetryAfter?.Delta ?? TimeSpan.FromSeconds(1))
        }).Build();
        // lab:end
    }

    public static ResiliencePipeline<HttpResponseMessage> Breaker(TimeProvider time)
    {
        // lab:begin Step 5: refuse calls for a while.
        return new ResiliencePipelineBuilder<HttpResponseMessage> { TimeProvider = time }.AddCircuitBreaker(new CircuitBreakerStrategyOptions<HttpResponseMessage>
        {
            FailureRatio = 0.5,
            MinimumThroughput = 4,
            SamplingDuration = TimeSpan.FromSeconds(10),
            BreakDuration = TimeSpan.FromSeconds(5),
            ShouldHandle = Transient()
        }).Build();
        // lab:end
    }

    /// <summary>As Retry, and each retry leaves a note.</summary>
    public static ResiliencePipeline<HttpResponseMessage> Noted(TimeProvider time, List<string> notes)
    {
        // lab:begin Step 6: nobody should have to guess why a run was slow.
        return new ResiliencePipelineBuilder<HttpResponseMessage> { TimeProvider = time }.AddRetry(new RetryStrategyOptions<HttpResponseMessage>
        {
            MaxRetryAttempts = 3, Delay = TimeSpan.FromSeconds(1), BackoffType = DelayBackoffType.Exponential, ShouldHandle = Transient(),
            OnRetry = args =>
            {
                var what = args.Outcome.Exception?.GetType().Name ?? ((int)args.Outcome.Result!.StatusCode).ToString(CultureInfo.InvariantCulture);
                notes.Add(string.Create(CultureInfo.InvariantCulture, $"attempt {args.AttemptNumber + 1}: {what}, waiting {args.RetryDelay.TotalSeconds} s"));
                return default;
            }
        }).Build();
        // lab:end
    }
}
