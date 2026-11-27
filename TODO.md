# TODO — `verbose-curl`

Roadmap for future improvements to the pure VerBose-Lang `libcurl` HTTP client package:

- [ ] **Response Header Capture**: Expose parsed/raw response headers into `Arena` via `CURLOPT_HEADERFUNCTION` / `CURLOPT_HEADERDATA`.
- [ ] **Multipart / Form-Data & File Upload**: Pure VerBose-Lang bindings for `curl_mime_*` (`curl_mime_init`, `curl_mime_addpart`, `curl_mime_name`, `curl_mime_data`, `curl_mime_filedata`).
- [ ] **Streaming / Chunked Callback Mode**: Allow caller-supplied `Arena`/callback handlers for large downloads or SSE streams without buffering the full body.
- [ ] **Retry & Backoff Helpers**: Built-in exponential backoff for transient `CURLE_OPERATION_TIMEDOUT` / HTTP `429`/`5xx` responses (used by `gonut-bot.vb`).
- [ ] **Cross-Platform CI Matrix**: Automated GitHub Actions CI testing `linux-x86_64`, `linux-arm64`, `macos-arm64`, and `windows-x86_64` against system `libcurl` (`--bounds-check` enabled).
