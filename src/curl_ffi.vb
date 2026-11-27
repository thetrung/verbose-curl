' verbose-curl: Raw C FFI bindings for system libcurl (-lcurl)
' 100% pure VerBose-Lang — zero C/C++ shims.
' Verified against /usr/include/curl/curl.h & /usr/include/curl/easy.h (libcurl 8.x).

' --- Global Init Flags ---
Public Static CURL_GLOBAL_NOTHING As Integer = 0
Public Static CURL_GLOBAL_SSL As Integer = 1
Public Static CURL_GLOBAL_WINSOCK As Integer = 2
Public Static CURL_GLOBAL_ALL As Integer = 3
Public Static CURL_GLOBAL_DEFAULT As Integer = 3
Public Static CURL_GLOBAL_ACK_EINTR As Integer = 4

' --- Error Buffer Size ---
Public Static CURL_ERROR_SIZE As Integer = 256

' --- Result Codes (CURLcode) ---
Public Static CURLE_OK As Integer = 0
Public Static CURLE_UNSUPPORTED_PROTOCOL As Integer = 1
Public Static CURLE_FAILED_INIT As Integer = 2
Public Static CURLE_URL_MALFORMAT As Integer = 3
Public Static CURLE_COULDNT_RESOLVE_PROXY As Integer = 5
Public Static CURLE_COULDNT_RESOLVE_HOST As Integer = 6
Public Static CURLE_COULDNT_CONNECT As Integer = 7
Public Static CURLE_HTTP2 As Integer = 16
Public Static CURLE_HTTP_RETURNED_ERROR As Integer = 22
Public Static CURLE_WRITE_ERROR As Integer = 23
Public Static CURLE_OUT_OF_MEMORY As Integer = 27
Public Static CURLE_OPERATION_TIMEDOUT As Integer = 28
Public Static CURLE_SSL_CONNECT_ERROR As Integer = 35
Public Static CURLE_ABORTED_BY_CALLBACK As Integer = 42
Public Static CURLE_TOO_MANY_REDIRECTS As Integer = 47
Public Static CURLE_GOT_NOTHING As Integer = 52
Public Static CURLE_SEND_ERROR As Integer = 55
Public Static CURLE_RECV_ERROR As Integer = 56
Public Static CURLE_SSL_CERTPROBLEM As Integer = 58
Public Static CURLE_SSL_CIPHER As Integer = 59
Public Static CURLE_PEER_FAILED_VERIFICATION As Integer = 60
Public Static CURLE_BAD_CONTENT_ENCODING As Integer = 61
Public Static CURLE_HTTP2_STREAM As Integer = 92

' --- Option Type Offsets ---
Public Static CURLOPTTYPE_LONG As Integer = 0
Public Static CURLOPTTYPE_OBJECTPOINT As Integer = 10000
Public Static CURLOPTTYPE_FUNCTIONPOINT As Integer = 20000
Public Static CURLOPTTYPE_OFF_T As Integer = 30000
Public Static CURLOPTTYPE_BLOB As Integer = 40000

' --- Easy Options (CURLoption) ---
Public Static CURLOPT_WRITEDATA As Integer = 10001          ' OBJECTPOINT + 1
Public Static CURLOPT_URL As Integer = 10002                ' STRINGPOINT + 2
Public Static CURLOPT_ERRORBUFFER As Integer = 10010        ' OBJECTPOINT + 10
Public Static CURLOPT_WRITEFUNCTION As Integer = 20011      ' FUNCTIONPOINT + 11
Public Static CURLOPT_TIMEOUT As Integer = 13               ' LONG + 13
Public Static CURLOPT_POSTFIELDS As Integer = 10015         ' OBJECTPOINT + 15
Public Static CURLOPT_USERAGENT As Integer = 10018          ' STRINGPOINT + 18
Public Static CURLOPT_HTTPHEADER As Integer = 10023         ' SLISTPOINT + 23
Public Static CURLOPT_HEADERDATA As Integer = 10029         ' OBJECTPOINT + 29
Public Static CURLOPT_CUSTOMREQUEST As Integer = 10036      ' STRINGPOINT + 36
Public Static CURLOPT_VERBOSE As Integer = 41               ' LONG + 41
Public Static CURLOPT_NOBODY As Integer = 44                ' LONG + 44
Public Static CURLOPT_FAILONERROR As Integer = 45           ' LONG + 45
Public Static CURLOPT_POST As Integer = 47                  ' LONG + 47
Public Static CURLOPT_FOLLOWLOCATION As Integer = 52        ' LONG + 52
Public Static CURLOPT_POSTFIELDSIZE As Integer = 60         ' LONG + 60
Public Static CURLOPT_SSL_VERIFYPEER As Integer = 64        ' LONG + 64
Public Static CURLOPT_MAXREDIRS As Integer = 68             ' LONG + 68
Public Static CURLOPT_CONNECTTIMEOUT As Integer = 78        ' LONG + 78
Public Static CURLOPT_HEADERFUNCTION As Integer = 20079     ' FUNCTIONPOINT + 79
Public Static CURLOPT_HTTPGET As Integer = 80               ' LONG + 80
Public Static CURLOPT_SSL_VERIFYHOST As Integer = 81        ' LONG + 81
Public Static CURLOPT_NOSIGNAL As Integer = 99              ' LONG + 99
Public Static CURLOPT_ACCEPT_ENCODING As Integer = 10102    ' STRINGPOINT + 102
Public Static CURLOPT_POSTFIELDSIZE_LARGE As Integer = 30120 ' OFF_T + 120
Public Static CURLOPT_COPYPOSTFIELDS As Integer = 10165     ' OBJECTPOINT + 165

' --- Info Constants (CURLINFO) ---
Public Static CURLINFO_STRING As Integer = 1048576          ' 0x100000
Public Static CURLINFO_LONG As Integer = 2097152            ' 0x200000
Public Static CURLINFO_DOUBLE As Integer = 3145728          ' 0x300000
Public Static CURLINFO_SLIST As Integer = 4194304           ' 0x400000
Public Static CURLINFO_OFF_T As Integer = 6291456           ' 0x600000

Public Static CURLINFO_EFFECTIVE_URL As Integer = 1048577   ' CURLINFO_STRING + 1
Public Static CURLINFO_RESPONSE_CODE As Integer = 2097154   ' CURLINFO_LONG + 2
Public Static CURLINFO_TOTAL_TIME As Integer = 3145731      ' CURLINFO_DOUBLE + 3
Public Static CURLINFO_SIZE_DOWNLOAD_T As Integer = 6291464 ' CURLINFO_OFF_T + 8
Public Static CURLINFO_CONTENT_TYPE As Integer = 1048594    ' CURLINFO_STRING + 18
Public Static CURLINFO_TOTAL_TIME_T As Integer = 6291506    ' CURLINFO_OFF_T + 50

' --- Global Lifecycle & Info ---
Declare Function curl_global_init(flags As Long) As Integer
Declare Sub curl_global_cleanup()
Declare Function curl_version() As Pointer
Declare Sub curl_free(p As Pointer)

' --- Easy Handle Lifecycle & Execution ---
Declare Function curl_easy_init() As Pointer
Declare Sub curl_easy_cleanup(handle As Pointer)
Declare Sub curl_easy_reset(handle As Pointer)
Declare Function curl_easy_setopt(handle As Pointer, opt As Integer, ...) As Integer
Declare Function curl_easy_perform(handle As Pointer) As Integer
Declare Function curl_easy_getinfo(handle As Pointer, info As Integer, ...) As Integer
Declare Function curl_easy_strerror(code As Integer) As Pointer
Declare Function curl_easy_escape(handle As Pointer, s As Pointer, length As Integer) As Pointer

' --- Header Linked List (curl_slist) ---
Declare Function curl_slist_append(list As Pointer, header As Pointer) As Pointer
Declare Sub curl_slist_free_all(list As Pointer)
