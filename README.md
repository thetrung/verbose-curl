# verbose-curl

Pure **VerBose-Lang** (`v0.18.3+`) zero-C-shim HTTP client wrapper for `libcurl`.
Repository: <https://github.com/thetrung/verbose-curl>

- **100% Pure `.vb`**: Uses VerBose-Lang's native variadic `Declare Function` (`curl_easy_setopt`, `curl_easy_getinfo`) and `AddressOf(CurlWriteCb)` callback directly against `-lcurl` — zero `.c`/`.cpp` shims.
- **Arena-Backed Responses**: Copies the final response body (NUL-terminated) into the caller's `Arena` and frees temporary heap buffers and `curl_slist` headers on every path.
- **Keep-Alive & Thread-Safe**: Reuses `CurlClient` handles across requests (`curl_easy_reset` preserves TCP/TLS connection pools) with `CURLOPT_NOSIGNAL=1` for safe `Async`/`Await` timeouts.

## Requirements

- `verbose` (`v0.18.3+`)
- `libcurl` (`curl` development headers/shared library, linked with `-lcurl`)

## Installation (`vpm`)

Add to your project's `verbose.toml`:

```toml
[dependencies]
verbose-curl = { git = "https://github.com/thetrung/verbose-curl.git" }
```

## Quick Start

```vb
Include "curl.vb"

Public Function main() As Integer
  CurlGlobalInit()
  Dim c As CurlClient = CurlClientNew()
  CurlClientSetTimeout(ByRef c, Long(10), Long(3))

  Dim a As Arena = ArenaCreate(16384)
  Dim resp As CurlResp = CurlGet(ByRef a, ByRef c, "http://127.0.0.1:8080/health")
  If resp.ok Then
    Printf("HTTP %d: %s\n", resp.httpStatus, String(resp.body))
  Else
    Printf("Error (%d): %s\n", resp.curlCode, resp.errMsg)
  End If

  ArenaDestroy(ByRef a)
  CurlClientFree(ByRef c)
  CurlGlobalCleanup()
  Return 0
End Function
```

Compile & run the included example:

```bash
verbose examples/01_http_get.vb -I src -lcurl -o /tmp/01_http_get && /tmp/01_http_get
```

Run the test suite:

```bash
verbose test tests/test_curl.vb -I src -lcurl
verbose test tests/test_curl.vb --bounds-check -I src -lcurl
```

## Public API (`src/curl.vb`)

| Category | Symbols |
| --- | --- |
| **Types** | `CurlClient(handle, timeoutSec, connectTimeoutSec, followRedirects, verifySsl)`, `CurlResp(ok, curlCode, httpStatus, body, bodyLen, errMsg)` |
| **Constants** | `CURL_GLOBAL_*`, `CURL_ERROR_SIZE`, `CURLE_*` (`CURLE_OK`, `CURLE_OPERATION_TIMEDOUT`, etc.), `CURLOPT_*`, `CURLINFO_*` (`CURLINFO_RESPONSE_CODE`, `CURLINFO_TOTAL_TIME_T`, etc.) |
| **Lifecycle & Config** | `CurlGlobalInit`, `CurlGlobalCleanup`, `CurlVersion`, `CurlErrStr`, `CurlClientNew`, `CurlClientFree`, `CurlClientIsValid`, `CurlClientSetTimeout`, `CurlClientSetVerifySsl`, `CurlClientSetFollowRedirects` |
| **HTTP Requests & URL** | `CurlRequest`, `CurlGet`, `CurlGetHeaders`, `CurlPostJson`, `CurlPostJsonLen`, `CurlPostJsonHeaders`, `CurlUrlEncode` |

## License

MIT — see [LICENSE](LICENSE).
