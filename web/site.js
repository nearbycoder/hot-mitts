'use strict'
const $ = (s, at = document) => at.querySelector(s), root = document.documentElement
const still = matchMedia('(prefers-reduced-motion: reduce)').matches

// ---- The page thaws as you go down it
let thaw = -1
function scroll() {
  const far = Math.max(1, root.scrollHeight - innerHeight * 1.6), t = Math.min(1, Math.max(0, (scrollY - innerHeight * .3) / far))
  $('header').classList.toggle('down', scrollY > innerHeight * .6)
  if (Math.abs(t - thaw) < .002) return
  thaw = t
  root.style.setProperty('--thaw', t.toFixed(3)); root.style.setProperty('--dawn', (t > .5 ? 66 + (t - .5) * 68 : t * 48).toFixed(1) + '%'); document.body.classList.toggle('spring', t > .5); $('#degrees').textContent = Math.round(t * 100) + ' %'
}
addEventListener('scroll', scroll, { passive: true }); addEventListener('resize', scroll); scroll()

// ---- Snow, as long as it is winter
if (!still) {
  const c = $('#snow'), g = c.getContext('2d'), flakes = Array.from({ length: 130 }, () => ({ x: Math.random(), y: Math.random(), r: .8 + Math.random() ** 3 * 4, s: Math.random() * 6.3 }))
  let w, h, last = 0, dirty = true
  const size = () => { const k = Math.min(2, devicePixelRatio || 1); w = innerWidth; h = innerHeight; c.width = w * k; c.height = h * k; g.setTransform(k, 0, 0, k, 0, 0) }
  addEventListener('resize', size); size()
  const fall = now => {
    const dt = Math.min(.05, (now - last) / 1000); last = now
    const amount = thaw < .64 && !document.hidden ? 1 - thaw : 0
    if (amount || dirty) { g.clearRect(0, 0, w, h); dirty = amount > 0 }
    if (amount) {
      g.fillStyle = '#fff'
      flakes.forEach((f, i) => {
        if (i / flakes.length > amount) return
        f.y += dt * (.03 + f.r * .022); f.x += dt * (.012 + Math.sin(now / 1700 + f.s) * .012)
        if (f.y > 1.02) { f.y = -.02; f.x = Math.random() } if (f.x > 1.02) f.x = -.02
        g.globalAlpha = Math.min(.9, .25 + f.r * .18); g.beginPath(); g.arc(f.x * w, f.y * h, f.r, 0, 6.3); g.fill()
      })
    }
    requestAnimationFrame(fall)
  }
  requestAnimationFrame(fall)
} else { $('#film').removeAttribute('autoplay'); $('#film').pause() }

// ---- Drag the mitt to thaw the picture
{
  const box = $('.compare'), range = $('input', box), set = v => { range.value = v; box.style.setProperty('--at', v + '%') }
  let mine = false
  range.addEventListener('input', () => { mine = true; set(range.value) })
  range.addEventListener('keydown', e => { const by = { ArrowLeft: -5, ArrowDown: -5, ArrowRight: 5, ArrowUp: 5 }[e.key]; if (by) { e.preventDefault(); mine = true; set(Math.min(100, Math.max(0, +range.value + by))) } })
  // it shows once what it does
  if (!still) new IntersectionObserver((e, o) => { if (!e[0].isIntersecting) return; o.disconnect(); const start = performance.now(); const step = now => { const t = (now - start) / 2600; if (mine || t >= 1) return; set(50 + Math.sin(t * Math.PI * 2) * 26 * (1 - t * .4)); requestAnimationFrame(step) }; requestAnimationFrame(step) }, { threshold: .55 }).observe(box)
}

// ---- The quilt
const colours = ['#e5484d', '#1fa59b', '#4b2e73', '#fff3da', '#3f6edb', '#ffc145', '#52d3a2', '#2a2350']
fetch('./patches.json').then(r => r.json()).then(all => {
  const quilt = $('#patches'), label = $('#label')
  const show = (b, p) => { for (const o of quilt.children) { o.setAttribute('aria-pressed', o === b); o.tabIndex = o === b ? 0 : -1 } label.innerHTML = ''; const h = document.createElement('h3'), t = document.createElement('p'); h.textContent = p.name; t.textContent = p.about; label.append(h, t) }
  all.forEach((p, i) => {
    const b = document.createElement('button'), img = new Image(192, 192)
    b.type = 'button'; b.style.setProperty('--c', colours[(i + Math.floor(i / 8) * 3) % colours.length]); b.setAttribute('aria-label', p.name); b.setAttribute('aria-pressed', i === 0); b.tabIndex = i ? -1 : 0
    img.loading = 'lazy'; img.alt = ''; img.src = `./pictures/patches/${p.id}.webp`; b.append(img)
    b.addEventListener('pointerenter', () => show(b, p)); b.addEventListener('focus', () => show(b, p)); b.addEventListener('click', () => show(b, p))
    quilt.append(b)
  })
  // the whole quilt is one stop for the Tab key, the arrow keys move inside it
  quilt.addEventListener('keydown', e => {
    const a = [...quilt.children], wide = a.findIndex(b => b.offsetTop > a[0].offsetTop), to = { ArrowLeft: -1, ArrowRight: 1, ArrowUp: -wide, ArrowDown: wide }[e.key], b = to && a[a.indexOf(document.activeElement) + to]
    if (to) e.preventDefault(); if (b) b.focus()
  })
})

// ---- The trailer (without JavaScript the link simply opens the film)
{
  const cinema = $('#cinema'), film = $('video', cinema)
  $('#watch').addEventListener('click', e => { if (!cinema.showModal) return; e.preventDefault(); cinema.showModal(); $('#film').pause(); film.currentTime = 0; film.play().catch(() => {}) })
  cinema.addEventListener('click', e => { if (e.target === cinema) cinema.close() })
  cinema.addEventListener('close', () => { film.pause(); if (!still) $('#film').play().catch(() => {}) })
}

// ---- Offer the download for this computer first
{
  const ua = navigator.userAgent, touch = navigator.maxTouchPoints > 1
  const file = /Android/.test(ua) ? 'Android' : /iPhone|iPad/.test(ua) || (/Mac/.test(ua) && touch) ? 'iOS' : /Windows/.test(ua) ? 'Windows' : /Mac/.test(ua) ? 'macOS' : /Linux/.test(ua) ? 'Linux' : ''
  const a = file && $(`[data-file^="HotMitts-${file}"]`)
  if (a) { a.parentElement.classList.add('mine'); $('#get').textContent = `Download for ${{ macOS: 'Mac', iOS: 'iPhone' }[file] ?? file}`; if (file !== 'iOS') $('#get').href = a.href }
  // how big each file is, once there is a release
  fetch('https://api.github.com/repos/nearbycoder/hot-mitts/releases/latest').then(r => r.ok ? r.json() : null).then(r => { for (const f of r?.assets ?? []) { const s = $(`[data-file="${f.name}"] span`); if (s) s.textContent += `, ${Math.round(f.size / 1048576)} MB` } }).catch(() => {})
}
