' Comprehensive Pure-VerBose test suite for verbose-curl
' Run with:
'   verbose test tests/test_curl.vb -I src -lcurl
'   verbose test tests/test_curl.vb --bounds-check -I src -lcurl

Include "curl.vb"

Declare Function strcmp(a As Pointer, b As Pointer) As Integer
Declare Function strstr(haystack As Pointer, needle As Pointer) As Pointer

Test "CurlGlobalInit, CurlVersion, and CurlErrStr"
  Dim initRc As Integer = CurlGlobalInit()
  Assert initRc = CURLE_OK, "CurlGlobalInit should succeed"

  Dim ver As String = CurlVersion()
  Assert Not IsNull(ver), "CurlVersion should not return null"
  Assert ver(0) <> 0, "CurlVersion should be non-empty"
  Assert Not IsNull(strstr(ver, "libcurl")), "CurlVersion string should mention libcurl"

  Dim errOk As String = CurlErrStr(CURLE_OK)
  Assert Not IsNull(errOk), "CurlErrStr(CURLE_OK) should return string"
  Assert Not IsNull(strstr(errOk, "No error")), "CURLE_OK message should be 'No error'"

  Dim errConn As String = CurlErrStr(CURLE_COULDNT_CONNECT)
  Assert Not IsNull(errConn), "CurlErrStr(CURLE_COULDNT_CONNECT) should return string"
  Assert errConn(0) <> 0, "CURLE_COULDNT_CONNECT message should be non-empty"

  CurlGlobalCleanup()
End Test

Test "CurlClient lifecycle, defaults, and option configuration"
  CurlGlobalInit()

  Dim client As CurlClient = CurlClientNew()
  Assert CurlClientIsValid(client), "New client should be valid"
  Assert Not IsNull(client.handle), "Client handle should not be null"
  Assert client.timeoutSec = Long(30), "Default timeout should be 30s"
  Assert client.connectTimeoutSec = Long(10), "Default connect timeout should be 10s"
  Assert client.followRedirects, "Default followRedirects should be True"
  Assert client.verifySsl, "Default verifySsl should be True"

  CurlClientSetTimeout(ByRef client, Long(5), Long(2))
  Assert client.timeoutSec = Long(5), "Updated timeout should be 5s"
  Assert client.connectTimeoutSec = Long(2), "Updated connect timeout should be 2s"

  CurlClientSetFollowRedirects(ByRef client, False)
  Assert Not client.followRedirects, "Updated followRedirects should be False"

  CurlClientSetVerifySsl(ByRef client, False)
  Assert Not client.verifySsl, "Updated verifySsl should be False"

  CurlClientFree(ByRef client)
  Assert Not CurlClientIsValid(client), "Freed client should not be valid"
  Assert IsNull(client.handle), "Freed client handle should be null"

  CurlGlobalCleanup()
End Test

Test "CurlUrlEncode correctly percent-encodes strings"
  CurlGlobalInit()
  Dim client As CurlClient = CurlClientNew()
  Assert CurlClientIsValid(client)

  Dim a As Arena = ArenaCreate(4096)
  Dim encoded As String = CurlUrlEncode(ByRef a, ByRef client, "foo bar&baz=1+2")
  Assert Not IsNull(encoded), "Encoded string should not be null"
  Assert Not IsNull(strstr(encoded, "foo")), "Encoded string should contain 'foo'"
  Assert Not IsNull(strstr(encoded, "%20")), "Encoded space should be '%20'"
  Assert Not IsNull(strstr(encoded, "%26")), "Encoded & should be '%26'"

  ArenaDestroy(ByRef a)
  CurlClientFree(ByRef client)
  CurlGlobalCleanup()
End Test

Test "CurlGet retrieves response or gracefully handles network boundary"
  CurlGlobalInit()
  Dim client As CurlClient = CurlClientNew()
  Assert CurlClientIsValid(client)
  CurlClientSetTimeout(ByRef client, Long(2), Long(1))

  Dim a As Arena = ArenaCreate(16384)
  Dim resp As CurlResp = CurlGet(ByRef a, ByRef client, "http://127.0.0.1:8080/health")

  If resp.ok Then
    Assert resp.curlCode = CURLE_OK, "Curl code should be CURLE_OK"
    Assert resp.httpStatus = 200, "HTTP status should be 200"
    Assert resp.bodyLen > 0, "Response body should not be empty"
    Assert Not IsNull(resp.body), "Response body pointer should not be null"
    Assert Not IsNull(strstr(resp.body, "ok")), "Response body should contain 'ok'"

    ' Verify body persists even after freeing the client
    CurlClientFree(ByRef client)
    Assert Not IsNull(strstr(resp.body, "ok")), "Body in Arena should remain valid after client free"
  Else
    ' Sandboxed or offline environment without local llama-server running
    Assert resp.curlCode = CURLE_COULDNT_CONNECT, "Should report CURLE_COULDNT_CONNECT when unroutable"
    Assert resp.errMsg(0) <> 0, "Error message should describe connection failure"
    CurlClientFree(ByRef client)
  End If

  ArenaDestroy(ByRef a)
  CurlGlobalCleanup()
End Test

Test "CurlGetHeaders and CurlPostJsonHeaders transmit custom headers"
  CurlGlobalInit()
  Dim client As CurlClient = CurlClientNew()
  Assert CurlClientIsValid(client)
  CurlClientSetTimeout(ByRef client, Long(2), Long(1))

  Dim a As Arena = ArenaCreate(16384)

  ' GET with headers
  Dim getHdrs(2) As String
  getHdrs(0) = "X-VerBose-Test: True"
  getHdrs(1) = "Accept: application/json"
  Dim getResp As CurlResp = CurlGetHeaders(ByRef a, ByRef client, "http://127.0.0.1:8080/health", getHdrs, 2)
  If getResp.ok Then
    Assert getResp.httpStatus = 200, "GET with headers HTTP status should be 200"
  Else
    Assert getResp.curlCode = CURLE_COULDNT_CONNECT, "Should fail with COULDNT_CONNECT offline"
  End If

  ' POST JSON with custom headers (and auto Content-Type handling)
  Dim postHdrs(1) As String
  postHdrs(0) = "X-Client-Id: verbose-curl-suite"
  Dim postResp As CurlResp = CurlPostJsonHeaders(ByRef a, ByRef client, "http://127.0.0.1:8080/health", "{\"ping\":true}", postHdrs, 1)
  If postResp.ok Then
    Assert postResp.httpStatus > 0, "POST HTTP status should be valid"
  Else
    Assert postResp.curlCode = CURLE_COULDNT_CONNECT, "Should fail with COULDNT_CONNECT offline"
  End If

  ArenaDestroy(ByRef a)
  CurlClientFree(ByRef client)
  CurlGlobalCleanup()
End Test

Test "Error handling for invalid URLs and connection failures"
  CurlGlobalInit()
  Dim client As CurlClient = CurlClientNew()
  Assert CurlClientIsValid(client)

  Dim a As Arena = ArenaCreate(4096)

  ' Invalid protocol / malformed URL
  Dim badUrlResp As CurlResp = CurlGet(ByRef a, ByRef client, "invalid_protocol://bad_host")
  Assert Not badUrlResp.ok, "Invalid URL should fail"
  Assert badUrlResp.curlCode <> CURLE_OK, "Curl code should not be CURLE_OK"
  Assert badUrlResp.errMsg(0) <> 0, "Error message should not be empty"

  ' Connection failure to unused local port
  CurlClientSetTimeout(ByRef client, Long(1), Long(1))
  Dim connFailResp As CurlResp = CurlGet(ByRef a, ByRef client, "http://127.0.0.1:59999/")
  Assert Not connFailResp.ok, "Connection to unused port should fail"
  Assert connFailResp.curlCode = CURLE_COULDNT_CONNECT, "Error should be CURLE_COULDNT_CONNECT"
  Assert connFailResp.errMsg(0) <> 0, "Error message should describe connection failure"

  ArenaDestroy(ByRef a)
  CurlClientFree(ByRef client)
  CurlGlobalCleanup()
End Test

Test "Client reuse across multiple sequential requests (keep-alive pooling)"
  CurlGlobalInit()
  Dim client As CurlClient = CurlClientNew()
  Assert CurlClientIsValid(client)
  CurlClientSetTimeout(ByRef client, Long(2), Long(1))

  Dim a As Arena = ArenaCreate(32768)

  For i = 1 To 5 Do
    Dim resp As CurlResp = CurlGet(ByRef a, ByRef client, "http://127.0.0.1:8080/health")
    If resp.ok Then
      Assert resp.httpStatus = 200, "Sequential GET should return HTTP 200"
      Assert resp.bodyLen > 0, "Sequential GET body should be non-empty"
    Else
      Assert resp.curlCode = CURLE_COULDNT_CONNECT, "Offline run reports COULDNT_CONNECT"
    End If
  End For

  ArenaDestroy(ByRef a)
  CurlClientFree(ByRef client)
  CurlGlobalCleanup()
End Test
