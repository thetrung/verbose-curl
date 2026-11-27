' verbose-curl: Idiomatic, zero-GC, Arena-friendly HTTP client for VerBose-Lang
' 100% pure VerBose-Lang — links directly against system libcurl (-lcurl).

Include "curl_ffi.vb"

Declare Function memcpy(dst As Pointer, src As Pointer, n As Long) As Pointer

Public Structure CurlClient
  Dim handle As Pointer
  Dim timeoutSec As Long
  Dim connectTimeoutSec As Long
  Dim followRedirects As Boolean
  Dim verifySsl As Boolean
End Structure

Public Structure CurlResp
  Dim ok As Boolean
  Dim curlCode As Integer
  Dim httpStatus As Integer
  Dim body As Pointer
  Dim bodyLen As Integer
  Dim errMsg As String
End Structure

Private Structure CurlGrowBuf
  Dim buf As Pointer
  Dim len As Long
  Dim cap As Long
  Dim oom As Boolean
End Structure

' Max response body size accepted by CurlWriteCb (512 MiB; fits safely in 32-bit Integer bodyLen).
Private Static CURL_MAX_BODY_BYTES As Long = 536870912

' --- Internal Helpers ---

Private Function CurlStrLen(s As Pointer) As Integer
  If IsNull(s) Then
    Return 0
  End If
  Dim n As Integer = 0
  Dim ch As Integer = s(0)
  While (ch And 255) <> 0 Do
    n = n + 1
    ch = s(n)
  End While
  Return n
End Function

Private Function CurlStrEq(a As Pointer, b As Pointer) As Boolean
  If IsNull(a) Or IsNull(b) Then
    Return IsNull(a) And IsNull(b)
  End If
  Dim i As Integer = 0
  While True Do
    Dim ca As Integer = a(i)
    Dim cb As Integer = b(i)
    ca = ca And 255
    cb = cb And 255
    If ca <> cb Then
      Return False
    End If
    If ca = 0 Then
      Return True
    End If
    i = i + 1
  End While
  Return False
End Function

Private Function CurlHasPrefixCI(s As Pointer, prefix As Pointer) As Boolean
  If IsNull(s) Or IsNull(prefix) Then
    Return False
  End If
  Dim i As Integer = 0
  While True Do
    Dim cp As Integer = prefix(i)
    cp = cp And 255
    If cp = 0 Then
      Return True
    End If
    Dim cs As Integer = s(i)
    cs = cs And 255
    If (cs >= 65) And (cs <= 90) Then
      cs = cs + 32
    End If
    If (cp >= 65) And (cp <= 90) Then
      cp = cp + 32
    End If
    If cs <> cp Then
      Return False
    End If
    i = i + 1
  End While
  Return False
End Function

Private Function CurlCopyCStrArena(ByRef a As Arena, src As Pointer) As String
  If IsNull(src) Then
    Return ""
  End If
  Dim n As Integer = CurlStrLen(src)
  If n <= 0 Then
    Return ""
  End If
  Dim dst As Pointer = ArenaAllocBytes(ByRef a, n + 1)
  If IsNull(dst) Then
    Return ""
  End If
  memcpy(dst, src, Long(n))
  dst(n) = 0
  Return dst
End Function

' Pure VerBose-Lang libcurl write callback (C ABI: size_t cb(char*, size_t, size_t, void*))
Private Function CurlWriteCb(data As Pointer, size As Long, nmemb As Long, userdata As Pointer) As Long
  If IsNull(userdata) Then
    Return Long(0)
  End If
  Dim total As Long = size * nmemb
  If total <= Long(0) Then
    Return Long(0)
  End If
  If IsNull(data) Then
    Return Long(0)
  End If

  Dim gb As CurlGrowBuf = PtrRead(userdata, CurlGrowBuf)
  If gb.oom Then
    Return Long(0)
  End If

  If (total > CURL_MAX_BODY_BYTES) Or (gb.len > (CURL_MAX_BODY_BYTES - total)) Then
    gb.oom = True
    PtrWrite(userdata, CurlGrowBuf, gb)
    Return Long(0)
  End If

  Dim needed As Long = gb.len + total + Long(1)
  If needed > gb.cap Then
    Dim newCap As Long = gb.cap
    If newCap < Long(4096) Then
      newCap = Long(4096)
    End If
    While newCap < needed Do
      newCap = newCap * Long(2)
    End While
    Dim newBuf As Pointer = HeapRealloc(gb.buf, Byte, newCap)
    If IsNull(newBuf) Then
      gb.oom = True
      PtrWrite(userdata, CurlGrowBuf, gb)
      Return Long(0)
    End If
    gb.buf = newBuf
    gb.cap = newCap
  End If

  memcpy(PtrAdd(gb.buf, gb.len), data, total)
  gb.len = gb.len + total
  PtrWrite(PtrAdd(gb.buf, gb.len), Byte, Byte(0))
  PtrWrite(userdata, CurlGrowBuf, gb)
  Return total
End Function

Private Function CurlMakeErrResp(code As Integer, httpStatus As Integer, msg As String) As CurlResp
  Dim r As CurlResp With (
    ok = False,
    curlCode = code,
    httpStatus = httpStatus,
    body = "",
    bodyLen = 0,
    errMsg = msg
  )
  Return r
End Function

' --- Global & Client Lifecycle ---

Public Function CurlGlobalInit() As Integer
  Return curl_global_init(Long(CURL_GLOBAL_DEFAULT))
End Function

Public Sub CurlGlobalCleanup()
  curl_global_cleanup()
End Sub

Public Function CurlVersion() As String
  Dim v As Pointer = curl_version()
  If IsNull(v) Then
    Return ""
  End If
  Return v
End Function

Public Function CurlErrStr(code As Integer) As String
  Dim s As Pointer = curl_easy_strerror(code)
  If IsNull(s) Then
    Return ""
  End If
  Return s
End Function

Public Function CurlClientNew() As CurlClient
  Dim h As Pointer = curl_easy_init()
  Dim c As CurlClient With (
    handle = h,
    timeoutSec = Long(30),
    connectTimeoutSec = Long(10),
    followRedirects = True,
    verifySsl = True
  )
  Return c
End Function

Public Sub CurlClientFree(ByRef c As CurlClient)
  If Not IsNull(c.handle) Then
    curl_easy_cleanup(c.handle)
    c.handle = 0
  End If
End Sub

Public Function CurlClientIsValid(c As CurlClient) As Boolean
  Return Not IsNull(c.handle)
End Function

Public Sub CurlClientSetTimeout(ByRef c As CurlClient, totalSec As Long, connectSec As Long)
  If totalSec < Long(0) Then
    c.timeoutSec = Long(0)
  Else
    c.timeoutSec = totalSec
  End If
  If connectSec < Long(0) Then
    c.connectTimeoutSec = Long(0)
  Else
    c.connectTimeoutSec = connectSec
  End If
End Sub

Public Sub CurlClientSetVerifySsl(ByRef c As CurlClient, verify As Boolean)
  c.verifySsl = verify
End Sub

Public Sub CurlClientSetFollowRedirects(ByRef c As CurlClient, follow As Boolean)
  c.followRedirects = follow
End Sub

' --- HTTP Requests ---

Public Function CurlRequest(ByRef a As Arena, ByRef c As CurlClient, method As String, url As String, body As Pointer, bodyLen As Integer, headers() As String, headerCount As Integer) As CurlResp
  If IsNull(c.handle) Then
    Return CurlMakeErrResp(CURLE_FAILED_INIT, 0, CurlErrStr(CURLE_FAILED_INIT))
  End If
  If IsNull(url) Then
    Return CurlMakeErrResp(CURLE_URL_MALFORMAT, 0, CurlErrStr(CURLE_URL_MALFORMAT))
  End If
  If bodyLen < 0 Then
    Return CurlMakeErrResp(CURLE_FAILED_INIT, 0, "negative request body length")
  End If
  If (bodyLen > 0) And IsNull(body) Then
    Return CurlMakeErrResp(CURLE_FAILED_INIT, 0, "null request body with positive length")
  End If

  ' Reset per-request options while preserving connection/TLS session pool.
  curl_easy_reset(c.handle)

  Dim errBuf(256) As Byte
  errBuf(0) = 0

  curl_easy_setopt(c.handle, CURLOPT_URL, url)
  curl_easy_setopt(c.handle, CURLOPT_NOSIGNAL, Long(1))
  curl_easy_setopt(c.handle, CURLOPT_USERAGENT, "verbose-curl/0.1.0")
  curl_easy_setopt(c.handle, CURLOPT_ERRORBUFFER, AddressOf(errBuf(0)))

  If c.timeoutSec > Long(0) Then
    curl_easy_setopt(c.handle, CURLOPT_TIMEOUT, c.timeoutSec)
  End If
  If c.connectTimeoutSec > Long(0) Then
    curl_easy_setopt(c.handle, CURLOPT_CONNECTTIMEOUT, c.connectTimeoutSec)
  End If

  If c.followRedirects Then
    curl_easy_setopt(c.handle, CURLOPT_FOLLOWLOCATION, Long(1))
    curl_easy_setopt(c.handle, CURLOPT_MAXREDIRS, Long(10))
  Else
    curl_easy_setopt(c.handle, CURLOPT_FOLLOWLOCATION, Long(0))
  End If

  If c.verifySsl Then
    curl_easy_setopt(c.handle, CURLOPT_SSL_VERIFYPEER, Long(1))
    curl_easy_setopt(c.handle, CURLOPT_SSL_VERIFYHOST, Long(2))
  Else
    curl_easy_setopt(c.handle, CURLOPT_SSL_VERIFYPEER, Long(0))
    curl_easy_setopt(c.handle, CURLOPT_SSL_VERIFYHOST, Long(0))
  End If

  ' Configure HTTP method and request payload
  If IsNull(method) Or CurlStrEq(method, "GET") Then
    If (Not IsNull(body)) And (bodyLen > 0) Then
      curl_easy_setopt(c.handle, CURLOPT_CUSTOMREQUEST, "GET")
      curl_easy_setopt(c.handle, CURLOPT_POSTFIELDS, body)
      curl_easy_setopt(c.handle, CURLOPT_POSTFIELDSIZE, Long(bodyLen))
    Else
      curl_easy_setopt(c.handle, CURLOPT_HTTPGET, Long(1))
    End If
  Else
    If CurlStrEq(method, "HEAD") Then
      curl_easy_setopt(c.handle, CURLOPT_NOBODY, Long(1))
    Else
      If CurlStrEq(method, "POST") Then
        curl_easy_setopt(c.handle, CURLOPT_POST, Long(1))
        If (Not IsNull(body)) And (bodyLen > 0) Then
          curl_easy_setopt(c.handle, CURLOPT_POSTFIELDS, body)
          curl_easy_setopt(c.handle, CURLOPT_POSTFIELDSIZE, Long(bodyLen))
        Else
          curl_easy_setopt(c.handle, CURLOPT_POSTFIELDS, "")
          curl_easy_setopt(c.handle, CURLOPT_POSTFIELDSIZE, Long(0))
        End If
      Else
        curl_easy_setopt(c.handle, CURLOPT_CUSTOMREQUEST, method)
        If (Not IsNull(body)) And (bodyLen > 0) Then
          curl_easy_setopt(c.handle, CURLOPT_POSTFIELDS, body)
          curl_easy_setopt(c.handle, CURLOPT_POSTFIELDSIZE, Long(bodyLen))
        Else
          If Not IsNull(body) Then
            curl_easy_setopt(c.handle, CURLOPT_POSTFIELDS, "")
            curl_easy_setopt(c.handle, CURLOPT_POSTFIELDSIZE, Long(0))
          End If
        End If
      End If
    End If
  End If

  ' Build custom header list
  Dim slist As Pointer = 0
  If (headerCount > 0) And (Not IsNull(headers)) Then
    For i = 0 To headerCount - 1 Do
      Dim hLine As String = headers(i)
      If Not IsNull(hLine) Then
        Dim nextNode As Pointer = curl_slist_append(slist, hLine)
        If IsNull(nextNode) Then
          If Not IsNull(slist) Then
            curl_slist_free_all(slist)
          End If
          Return CurlMakeErrResp(CURLE_OUT_OF_MEMORY, 0, CurlErrStr(CURLE_OUT_OF_MEMORY))
        End If
        slist = nextNode
      End If
    End For
    If Not IsNull(slist) Then
      curl_easy_setopt(c.handle, CURLOPT_HTTPHEADER, slist)
    End If
  End If

  ' Wire pure-VerBose write callback
  Dim gb As CurlGrowBuf With ( buf = 0, len = Long(0), cap = Long(0), oom = False )
  curl_easy_setopt(c.handle, CURLOPT_WRITEFUNCTION, AddressOf(CurlWriteCb))
  curl_easy_setopt(c.handle, CURLOPT_WRITEDATA, AddressOf(gb))

  Dim rc As Integer = curl_easy_perform(c.handle)

  Dim statusLong As Long = Long(0)
  curl_easy_getinfo(c.handle, CURLINFO_RESPONSE_CODE, ByRef statusLong)
  Dim httpStatus As Integer = Integer(statusLong)

  ' Always free header slist before returning
  If Not IsNull(slist) Then
    curl_slist_free_all(slist)
  End If

  If gb.oom Then
    If Not IsNull(gb.buf) Then
      HeapFree(gb.buf)
    End If
    Return CurlMakeErrResp(CURLE_OUT_OF_MEMORY, httpStatus, CurlErrStr(CURLE_OUT_OF_MEMORY))
  End If

  ' Copy response body + NUL terminator into caller's Arena, then free temp heap buffer
  Dim outBody As Pointer = ""
  Dim outLen As Integer = 0
  If (gb.len > Long(0)) And (Not IsNull(gb.buf)) Then
    outLen = Integer(gb.len)
    Dim arenaBuf As Pointer = ArenaAllocBytes(ByRef a, outLen + 1)
    If IsNull(arenaBuf) Then
      HeapFree(gb.buf)
      Return CurlMakeErrResp(CURLE_OUT_OF_MEMORY, httpStatus, "arena allocation failed for response body")
    End If
    memcpy(arenaBuf, gb.buf, gb.len)
    arenaBuf(outLen) = 0
    outBody = arenaBuf
  End If
  If Not IsNull(gb.buf) Then
    HeapFree(gb.buf)
  End If

  Dim errText As String = ""
  Dim okFlag As Boolean = (rc = CURLE_OK)
  If Not okFlag Then
    Dim firstByte As Integer = errBuf(0)
    If (firstByte And 255) <> 0 Then
      errText = CurlCopyCStrArena(ByRef a, AddressOf(errBuf(0)))
    Else
      errText = CurlErrStr(rc)
    End If
  End If

  Dim resp As CurlResp With (
    ok = okFlag,
    curlCode = rc,
    httpStatus = httpStatus,
    body = outBody,
    bodyLen = outLen,
    errMsg = errText
  )
  Return resp
End Function

Public Function CurlGet(ByRef a As Arena, ByRef c As CurlClient, url As String) As CurlResp
  Return CurlRequest(ByRef a, ByRef c, "GET", url, Pointer(0), 0, Pointer(0), 0)
End Function

Public Function CurlGetHeaders(ByRef a As Arena, ByRef c As CurlClient, url As String, headers() As String, headerCount As Integer) As CurlResp
  Return CurlRequest(ByRef a, ByRef c, "GET", url, Pointer(0), 0, headers, headerCount)
End Function

Public Function CurlPostJsonLen(ByRef a As Arena, ByRef c As CurlClient, url As String, jsonBody As Pointer, bodyLen As Integer) As CurlResp
  Dim hdrs(1) As String
  hdrs(0) = "Content-Type: application/json"
  Return CurlRequest(ByRef a, ByRef c, "POST", url, jsonBody, bodyLen, hdrs, 1)
End Function

Public Function CurlPostJson(ByRef a As Arena, ByRef c As CurlClient, url As String, jsonBody As String) As CurlResp
  Dim n As Integer = CurlStrLen(jsonBody)
  Return CurlPostJsonLen(ByRef a, ByRef c, url, jsonBody, n)
End Function

Public Function CurlPostJsonHeaders(ByRef a As Arena, ByRef c As CurlClient, url As String, jsonBody As String, headers() As String, headerCount As Integer) As CurlResp
  Dim n As Integer = CurlStrLen(jsonBody)
  If (headerCount <= 0) Or IsNull(headers) Then
    Return CurlPostJsonLen(ByRef a, ByRef c, url, jsonBody, n)
  End If

  Dim hasContentType As Boolean = False
  For i = 0 To headerCount - 1 Do
    If CurlHasPrefixCI(headers(i), "content-type:") Then
      hasContentType = True
      Break
    End If
  End For

  If hasContentType Then
    Return CurlRequest(ByRef a, ByRef c, "POST", url, jsonBody, n, headers, headerCount)
  End If

  Dim total As Integer = headerCount + 1
  Dim merged() As String = HeapAlloc(String, total)
  If IsNull(merged) Then
    Return CurlMakeErrResp(CURLE_OUT_OF_MEMORY, 0, CurlErrStr(CURLE_OUT_OF_MEMORY))
  End If
  merged(0) = "Content-Type: application/json"
  For i = 0 To headerCount - 1 Do
    merged(i + 1) = headers(i)
  End For
  Dim resp As CurlResp = CurlRequest(ByRef a, ByRef c, "POST", url, jsonBody, n, merged, total)
  HeapFree(merged)
  Return resp
End Function

Public Function CurlUrlEncode(ByRef a As Arena, ByRef c As CurlClient, s As String) As String
  If IsNull(c.handle) Or IsNull(s) Then
    Return ""
  End If
  Dim esc As Pointer = curl_easy_escape(c.handle, s, 0)
  If IsNull(esc) Then
    Return ""
  End If
  Dim out As String = CurlCopyCStrArena(ByRef a, esc)
  curl_free(esc)
  Return out
End Function
