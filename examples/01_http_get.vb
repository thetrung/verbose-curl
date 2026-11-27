' Pure VerBose-Lang libcurl HTTP Client Example
' Build & run:
'   /home/thetrung/Documents/verbose-lang/verbose examples/01_http_get.vb -I src -lcurl -o /tmp/01_http_get && /tmp/01_http_get

Include "curl.vb"

Public Function main() As Integer
  Dim initRc As Integer = CurlGlobalInit()
  If initRc <> CURLE_OK Then
    Printf("CurlGlobalInit failed: %s\n", CurlErrStr(initRc))
    Return 1
  End If

  Printf("libcurl version: %s\n", CurlVersion())

  Dim client As CurlClient = CurlClientNew()
  If Not CurlClientIsValid(client) Then
    Printf("CurlClientNew failed\n")
    CurlGlobalCleanup()
    Return 1
  End If

  CurlClientSetTimeout(ByRef client, Long(5), Long(2))

  Dim arena As Arena = ArenaCreate(16384)
  Dim encoded As String = CurlUrlEncode(ByRef arena, ByRef client, "hello world & verbose-curl")
  Printf("URL-encoded: %s\n", encoded)

  Dim resp As CurlResp = CurlGet(ByRef arena, ByRef client, "http://127.0.0.1:8080/health")
  If resp.ok Then
    Printf("HTTP %d (%d bytes): %s\n", resp.httpStatus, resp.bodyLen, String(resp.body))
  Else
    Printf("Request failed (curl=%d): %s\n", resp.curlCode, resp.errMsg)
  End If

  ArenaDestroy(ByRef arena)
  CurlClientFree(ByRef client)
  CurlGlobalCleanup()
  Return 0
End Function
