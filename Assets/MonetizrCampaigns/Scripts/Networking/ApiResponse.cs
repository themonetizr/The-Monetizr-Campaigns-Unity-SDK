using System;

namespace Monetizr.SDK.Networking
{
    /// <summary>Why a request failed. Dns, Connection, Tls and Timeout are network failures: a new attempt may work.</summary>
    internal enum RequestFailure
    {
        None,

        /// <summary>The host name did not resolve (network still coming up, IPv6-only network, filtered DNS...).</summary>
        Dns,

        /// <summary>The host resolved, but the connection failed (refused, reset, unreachable).</summary>
        Connection,

        /// <summary>The secure connection could not be set up.</summary>
        Tls,

        Timeout,

        /// <summary>Aborted by a cancellation token or by <see cref="MonetizrHttpClient.Close"/>.</summary>
        Cancelled,

        /// <summary>
        /// The platform refused to send it: plain http while "Allow downloads over HTTP" is off (the Unity 6 default,
        /// and App Transport Security on iOS), or a malformed URL.
        /// </summary>
        Blocked,

        /// <summary>The server answered with an error status, or with content that could not be read.</summary>
        Http
    }

    /// <summary>The outcome of one request sent with <see cref="MonetizrHttpClient.SendAsync"/>.</summary>
    internal sealed class ApiResponse
    {
        public RequestFailure failure = RequestFailure.None;
        public long statusCode;
        public string text = "";
        public string error = "";

        public bool IsSuccess => failure == RequestFailure.None;

        public static bool IsNetworkFailure (RequestFailure failure)
        {
            return failure == RequestFailure.Dns
                || failure == RequestFailure.Connection
                || failure == RequestFailure.Tls
                || failure == RequestFailure.Timeout;
        }
    }

    /// <summary>A request to the Monetizr API that got no answer from the server. The message says why and where.</summary>
    internal sealed class ApiRequestException : Exception
    {
        public readonly RequestFailure failure;

        public ApiRequestException (RequestFailure failure, string message) : base(message)
        {
            this.failure = failure;
        }
    }
}
