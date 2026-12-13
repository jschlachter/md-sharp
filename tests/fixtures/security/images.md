# Malicious images

![x](javascript:alert(1))
![x](JAVASCRIPT:alert(1))
![x](data:text/html,<script>alert(1)</script>)
![x](data:image/svg+xml;base64,PHN2ZyBvbmxvYWQ9YWxlcnQoMSk+)
![x](vbscript:msgbox(1))

<img src="javascript:alert(1)">
<img src="data:image/svg+xml,<svg onload=alert(1)>">
<img srcset="javascript:alert(1) 1x, https://example.com/ok.png 2x">
<picture><source srcset="javascript:alert(1)"><img src="https://example.com/ok.png"></picture>
<img src=x onerror=alert(1)//>
<img """><script>alert(1)</script>">
