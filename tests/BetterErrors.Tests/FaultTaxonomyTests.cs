using System.Collections.Immutable;

namespace BetterErrors.Tests;

public sealed class FaultTaxonomyTests
{
    [Fact]
    public void ErrorCode_Equality_OrdinalComparison_Prefix_And_Parsing()
    {
        var empty = ErrorCode.Empty;
        Assert.True(empty.IsEmpty);
        Assert.Equal(string.Empty, empty.Value);
        Assert.Equal(string.Empty, empty.CategoryPrefix);
        Assert.Equal(empty, new ErrorCode(null));
        Assert.Equal(empty, new ErrorCode(string.Empty));
        Assert.Equal(empty, new ErrorCode("   "));

        ErrorCode c1 = "User.NotFound";
        ErrorCode c2 = "User.NotFound";
        ErrorCode lower = "user.notfound";
        ErrorCode noDot = "Timeout";

        Assert.Equal(c1, c2);
        Assert.True(c1 == c2);
        Assert.False(c1 != c2);
        Assert.NotEqual(c1, lower);
        Assert.Equal(c1.GetHashCode(), c2.GetHashCode());
        Assert.Equal("User", c1.CategoryPrefix);
        Assert.Equal("Timeout", noDot.CategoryPrefix);
        Assert.Equal("User.NotFound", (string)c1);
        Assert.Equal("User.NotFound", c1.ToString());
        Assert.True(noDot < lower);
        Assert.True(noDot <= c1);
        Assert.True(lower > c1);
        Assert.True(c2 >= c1);

        Assert.Equal("Order.Expired", ErrorCode.From("Order.Expired").Value);
        Assert.Throws<ArgumentException>(() => ErrorCode.From("   "));
        Assert.Throws<ArgumentNullException>(() => ErrorCode.From(null!));

        Assert.False(ErrorCode.TryParse(null, out var parsedNull));
        Assert.True(parsedNull.IsEmpty);
        Assert.False(ErrorCode.TryParse("  ", out _));
        Assert.True(ErrorCode.TryParse("Auth.Denied", out var parsed));
        Assert.Equal("Auth.Denied", parsed.Value);

        Assert.False(ErrorCode.General.IsEmpty);
        Assert.False(ErrorCode.Validation.IsEmpty);
        Assert.False(ErrorCode.NotFound.IsEmpty);
        Assert.False(ErrorCode.Conflict.IsEmpty);
        Assert.False(ErrorCode.Unauthorized.IsEmpty);
        Assert.False(ErrorCode.Forbidden.IsEmpty);
        Assert.False(ErrorCode.Timeout.IsEmpty);
        Assert.False(ErrorCode.Unavailable.IsEmpty);
        Assert.False(ErrorCode.RateLimited.IsEmpty);
        Assert.False(ErrorCode.Precondition.IsEmpty);
        Assert.False(ErrorCode.Unprocessable.IsEmpty);
        Assert.False(ErrorCode.Cancelled.IsEmpty);
        Assert.False(ErrorCode.Dependency.IsEmpty);
        Assert.False(ErrorCode.Unexpected.IsEmpty);
        Assert.False(ErrorCode.Aggregate.IsEmpty);
    }

    [Fact]
    public void AllBuiltInFaultSubclasses_HaveExpectedDefaultsAndProtocolCodes()
    {
        var cases = new (Fault Fault, ErrorCategory Category, ErrorSeverity Severity, bool Retryable, int Http, int Grpc)[]
        {
            (Fault.Error("g"), ErrorCategory.General, ErrorSeverity.Error, false, 400, 2),
            (Fault.NotFound("nf", resource: "User", identifier: 1), ErrorCategory.NotFound, ErrorSeverity.Error, false, 404, 5),
            (Fault.Validation("email", "bad"), ErrorCategory.Validation, ErrorSeverity.Error, false, 400, 3),
            (Fault.Conflict("dup", resource: "Email"), ErrorCategory.Conflict, ErrorSeverity.Error, false, 409, 6),
            (Fault.Unauthorized(), ErrorCategory.Unauthorized, ErrorSeverity.Error, false, 401, 16),
            (Fault.Forbidden(resource: "Doc", permission: "Write"), ErrorCategory.Forbidden, ErrorSeverity.Error, false, 403, 7),
            (Fault.Timeout(duration: TimeSpan.FromSeconds(5)), ErrorCategory.Timeout, ErrorSeverity.Error, true, 408, 4),
            (Fault.Unavailable(retryAfter: TimeSpan.FromSeconds(10)), ErrorCategory.Unavailable, ErrorSeverity.Error, true, 503, 14),
            (Fault.RateLimit(retryAfter: TimeSpan.FromSeconds(30), limit: 100), ErrorCategory.RateLimited, ErrorSeverity.Error, true, 429, 8),
            (Fault.Precondition("etag"), ErrorCategory.Precondition, ErrorSeverity.Error, false, 412, 9),
            (Fault.Unprocessable("semantic"), ErrorCategory.Unprocessable, ErrorSeverity.Error, false, 422, 3),
            (Fault.Cancelled(), ErrorCategory.Cancelled, ErrorSeverity.Warning, false, 499, 1),
            (Fault.Dependency("down", service: "Payments"), ErrorCategory.Dependency, ErrorSeverity.Error, true, 502, 14),
            (Fault.Unexpected(), ErrorCategory.Unexpected, ErrorSeverity.Critical, false, 500, 13),
            (Fault.Aggregate(new Fault[] { new Error("a"), new Error("b") }), ErrorCategory.Aggregate, ErrorSeverity.Error, false, 400, 2),
        };

        foreach (var (fault, category, severity, retryable, http, grpc) in cases)
        {
            Assert.Equal(category, fault.Category);
            Assert.Equal(severity, fault.Severity);
            Assert.Equal(retryable, fault.IsRetryable);
            Assert.Equal(http, fault.ToHttpStatusCode());
            Assert.Equal(grpc, fault.ToGrpcStatusCode());
            Assert.False(fault.Code.IsEmpty);
            Assert.Equal($"[{fault.Code}] {fault.Message}", fault.ToString());
        }
    }

    [Fact]
    public void ValidationError_NotFoundError_And_FieldError()
    {
        var f1 = new FieldError("Email", "Required", "User.Email");
        var f2 = new FieldError("Age", "Must be positive");
        Assert.Equal("Email: [User.Email] Required", f1.ToString());
        Assert.Equal("Age: Must be positive", f2.ToString());

        var v1 = Fault.Validation("Invalid input", f1, f2);
        Assert.Equal(2, v1.Errors.Length);

        var v2 = Fault.Validation("Invalid input", ImmutableArray.Create(f1));
        Assert.Single(v2.Errors);

        var v3 = Fault.Validation("Invalid input", new[] { f1, f2 }.AsEnumerable());
        Assert.Equal(2, v3.Errors.Length);

        var v4 = new ValidationError("Simple");
        Assert.Empty(v4.Errors);

        var v5 = ValidationError.ForField("Name", "Required");
        Assert.Single(v5.Errors);
        Assert.Equal("Name", v5.Errors[0].Field);
        Assert.Throws<ArgumentException>(() => ValidationError.ForField(" ", "bad"));

        var nf1 = Fault.NotFoundFor("Order");
        Assert.Equal("Order was not found.", nf1.Message);
        Assert.Equal("Order", nf1.Resource);
        Assert.Null(nf1.Identifier);

        var nf2 = NotFoundError.For("Order", 42);
        Assert.Equal("Order '42' was not found.", nf2.Message);
        Assert.Equal(42, nf2.Identifier);
        Assert.Throws<ArgumentException>(() => NotFoundError.For(""));
    }

    [Fact]
    public void AggregateError_Message_NeverThrows_And_Rollups()
    {
        var empty = new AggregateError(ImmutableArray<Fault>.Empty);
        Assert.Equal("Multiple errors occurred (0).", empty.Message);
        Assert.Equal(ErrorCategory.Aggregate, empty.Category);
        Assert.Equal(ErrorSeverity.Error, empty.Severity);
        Assert.False(empty.IsRetryable);

        var defaultArray = new AggregateError(default(ImmutableArray<Fault>));
        Assert.Empty(defaultArray.Errors);
        Assert.Equal("Multiple errors occurred (0).", defaultArray.Message);

        var single = new AggregateError([new TimeoutError("slow")]);
        Assert.Equal("slow", single.Message);
        Assert.Equal(ErrorCategory.Timeout, single.Category);
        Assert.True(single.IsRetryable);

        var custom = new AggregateError([new Error("a"), new Error("b")], "Custom summary");
        Assert.Equal("Custom summary", custom.Message);

        var multi = new AggregateError([new CancelledError(), new UnexpectedError("crash")]);
        Assert.Contains("2 errors occurred.", multi.Message);
        Assert.Equal(ErrorCategory.Aggregate, multi.Category);
        Assert.Equal(ErrorSeverity.Critical, multi.Severity);
        Assert.False(multi.IsRetryable);

        var allRetryable = new AggregateError([new TimeoutError(), new RateLimitError()]);
        Assert.True(allRetryable.IsRetryable);

        Assert.Throws<ArgumentNullException>(() => new AggregateError((IEnumerable<Fault>)null!));
    }

    [Fact]
    public void AggregateError_Flatten_And_NestedLookup()
    {
        var leaf1 = new NotFoundError("missing user", "User.NotFound");
        var leaf2 = new TimeoutError("db timeout", "Db.Timeout");
        var leaf3 = new Error("other");

        var flatAlready = new AggregateError([leaf1, leaf3]);
        Assert.Same(flatAlready, flatAlready.Flatten());

        var empty = new AggregateError(ImmutableArray<Fault>.Empty);
        Assert.Same(empty, empty.Flatten());

        var inner = new AggregateError([leaf1, leaf2]);
        var outer = new AggregateError([inner, leaf3])
        {
            Help = "retry later",
        };

        Assert.True(outer.Is<TimeoutError>());
        Assert.Same(leaf2, outer.As<TimeoutError>());
        Assert.True(outer.ContainsCode("User.NotFound"));
        Assert.True(outer.ContainsCode(ErrorCode.Aggregate));
        Assert.False(outer.ContainsCode("Nope.Code"));

        var flattened = outer.Flatten();
        Assert.Equal(3, flattened.Errors.Length);
        Assert.Same(leaf1, flattened.Errors[0]);
        Assert.Same(leaf2, flattened.Errors[1]);
        Assert.Same(leaf3, flattened.Errors[2]);
        Assert.Equal("retry later", flattened.Help);
    }

    [Fact]
    public void FromException_ChainsInnerExceptionsAndCapturesType()
    {
        var root = new InvalidOperationException("root");
        var middle = new TimeoutException("middle", root);
        var top = new ApplicationException("top", middle);

        var err = Error.FromException(top, "App.Boom");
        Assert.Equal("top", err.Message);
        Assert.Equal("App.Boom", err.Code.Value);
        Assert.Equal(typeof(ApplicationException).FullName, err.Metadata!["exception.type"]);

        var c1 = Assert.IsType<Error>(err.Cause);
        Assert.Equal("middle", c1.Message);
        Assert.Equal(typeof(TimeoutException).FullName, c1.Metadata!["exception.type"]);

        var c2 = Assert.IsType<Error>(c1.Cause);
        Assert.Equal("root", c2.Message);
        Assert.Null(c2.Cause);

        var unexpected = UnexpectedError.FromException(top);
        Assert.Equal(ErrorCategory.Unexpected, unexpected.Category);
        Assert.Equal(ErrorSeverity.Critical, unexpected.Severity);
        Assert.IsType<UnexpectedError>(unexpected.Cause);

        // Verify depth cap of 8 inner exceptions (total 9 nodes)
        Exception deep = new("leaf");
        for (var i = 0; i < 12; i++)
        {
            deep = new Exception($"lvl-{i}", deep);
        }

        Fault? cur = Fault.FromException(deep);
        var count = 0;
        while (cur is not null)
        {
            count++;
            cur = cur.Cause;
        }
        Assert.Equal(9, count);

        Assert.Throws<ArgumentNullException>(() => Error.FromException(null!));
        Assert.Throws<ArgumentNullException>(() => UnexpectedError.FromException(null!));
    }

    [Fact]
    public void Wrap_Is_As_ContainsCode_HasCode_And_FluentExtensions()
    {
        var root = new NotFoundError("user missing", "User.NotFound");
        var outer = root.Wrap(new DependencyError("downstream failed", service: "Identity"));

        Assert.True(outer.Is<DependencyError>());
        Assert.True(outer.Is<NotFoundError>());
        Assert.Same(root, outer.As<NotFoundError>());
        Assert.Null(outer.As<RateLimitError>());
        Assert.True(outer.HasCode(ErrorCode.Dependency));
        Assert.False(outer.HasCode("User.NotFound"));
        Assert.True(outer.ContainsCode("User.NotFound"));
        Assert.True(outer.ContainsCode(ErrorCode.Dependency));

        var annotated = root
            .WithCode("Custom.Code")
            .WithHelp("Check the ID")
            .WithMetadata("userId", 42)
            .WithMetadata([new KeyValuePair<string, object?>("traceId", "abc")])
            .WithSource();

        Assert.Equal("Custom.Code", annotated.Code.Value);
        Assert.Equal("Check the ID", annotated.Help);
        Assert.Equal(42, annotated.Metadata!["userId"]);
        Assert.Equal("abc", annotated.Metadata!["traceId"]);
        Assert.NotNull(annotated.Source);
        Assert.Contains(nameof(Wrap_Is_As_ContainsCode_HasCode_And_FluentExtensions), annotated.Source.Value.ToString());
        Assert.True(annotated.Source.Value.Line > 0);
        Assert.Equal("file.cs:12", new SourceLocation("file.cs", 12, null).ToString());
        Assert.Equal("()", Unit.Value.ToString());

        var withCause = new Error("outer").WithCause(root);
        Assert.Same(root, withCause.Cause);

        Assert.True(root.ToResult().IsFailure);
        Assert.True(root.ToResult<int>().IsFailure);
        Assert.Throws<ArgumentNullException>(() => root.Wrap(null!));
        Assert.Throws<ArgumentException>(() => root.WithMetadata("", 1));
        Assert.Throws<ArgumentException>(() => root.WithMetadata([new KeyValuePair<string, object?>("", 1)]));
    }

    [Fact]
    public void SubclassSpecificProperties_ArePreserved()
    {
        var nf = new NotFoundError("m", resource: "Order", identifier: "ORD-1");
        Assert.Equal("Order", nf.Resource);
        Assert.Equal("ORD-1", nf.Identifier);

        var conflict = new ConflictError("m", resource: "User");
        Assert.Equal("User", conflict.Resource);

        var forbidden = new ForbiddenError("m", resource: "Report", permission: "Read");
        Assert.Equal("Report", forbidden.Resource);
        Assert.Equal("Read", forbidden.Permission);

        var timeout = new TimeoutError("m", duration: TimeSpan.FromSeconds(3));
        Assert.Equal(TimeSpan.FromSeconds(3), timeout.Duration);

        var unavailable = new UnavailableError("m", retryAfter: TimeSpan.FromSeconds(15));
        Assert.Equal(TimeSpan.FromSeconds(15), unavailable.RetryAfter);

        var rateLimit = new RateLimitError("m", retryAfter: TimeSpan.FromMinutes(1), limit: 60);
        Assert.Equal(TimeSpan.FromMinutes(1), rateLimit.RetryAfter);
        Assert.Equal(60, rateLimit.Limit);

        var dep = new DependencyError("m", service: "Billing");
        Assert.Equal("Billing", dep.Service);
    }
}
