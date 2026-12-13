# External assets

<link rel="stylesheet" href="https://evil.example/x.css">
<style>@import url(https://evil.example/y.css); body { background: url(https://evil.example/z.png) }</style>
<style>@font-face { font-family: x; src: url(https://evil.example/f.woff) }</style>
<script type="module">import x from "https://evil.example/m.js"</script>
<meta http-equiv="refresh" content="0;url=https://evil.example">
<base href="https://evil.example/">
<div style="background:url(https://evil.example/t.png)">styled</div>
<svg><use href="https://evil.example/s.svg#a"/></svg>
<video src="https://evil.example/v.mp4"></video>
<audio src="https://evil.example/a.mp3"></audio>
