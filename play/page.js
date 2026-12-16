'use strict'
const $ = id => document.getElementById(id)
const canvas = $('canvas'), boot = $('boot'), seam = $('seam'), message = $('message')
const lines = [[0, 'Lighting the stove'], [.22, 'Freezing a valley'], [.45, 'Hiding buttons in the ice'], [.66, 'Knitting. Please hold'], [.86, 'Warming up the mitts']]
let game = null, goal = 0, shown = 0, over = false

// As sharp as the screen, but never more pixels than a graphics chip can paint sixty times a second.
const phone = matchMedia('(pointer: coarse)').matches
const sharp = () => Math.min(devicePixelRatio || 1, phone ? 2 : 2, Math.max(.75, Math.sqrt((phone ? 1.5e6 : 2.6e6) / Math.max(1, innerWidth * innerHeight))))

function sew() {
  if (over) return
  shown += (goal - shown) * .06
  seam.style.setProperty('--at', shown.toFixed(4))
  seam.setAttribute('aria-valuenow', Math.round(shown * 100))
  const line = lines.findLast(l => shown >= l[0])[1]
  if (message.textContent !== line) message.textContent = line
  requestAnimationFrame(sew)
}

// For some minutes after a release a browser may still show the page it knows, and the program that page asks for is gone. A fresh page helps; this is tried once.
const fresh = location.search === '?fresh'; if (fresh) history.replaceState(null, '', location.pathname)
const gone = () => get(build.loader, { cache: 'no-store' }).then(r => r.status === 404, () => false)

async function failed(reason) {
  console.error(reason); if (!game && !fresh && location.protocol !== 'file:' && await gone()) return location.replace('?fresh')
  over = true; boot.classList.remove('gone'); boot.classList.add('failed'); boot.hidden = false; $('retry').hidden = false
  message.textContent = typeof reason === 'string' && reason.length < 180 ? reason : 'The fire went out. Check the connection and try again.'
}

// The game draws under notches and rounded corners, but keeps its buttons away from them.
function insets() {
  if (!game) return
  const s = getComputedStyle($('probe')), k = sharp()
  game.Module.devicePixelRatio = k
  game.SendMessage('Hot Mitts', 'Insets', [s.paddingLeft, s.paddingTop, s.paddingRight, s.paddingBottom].map(v => Math.round((parseFloat(v) || 0) * k)).join(' '))
}

const save = () => { if (game) game.SendMessage('Hot Mitts', 'Keep') }

// Held upright, a phone shows the card from index.html and the game takes a break. Android can turn the picture by itself, as long as it fills the screen.
const upright = matchMedia('(orientation: portrait) and (pointer: coarse)'), rest = () => { if (game && upright.matches) game.SendMessage('Hot Mitts', 'Rest') }
upright.addEventListener('change', rest)
if (document.fullscreenEnabled && screen.orientation && screen.orientation.lock) $('turn').hidden = false
$('turn').addEventListener('click', () => $('game').requestFullscreen({ navigationUI: 'hide' }).then(() => screen.orientation.lock('landscape')).catch(e => console.warn(String(e))))

// What a browser refuses, such as catching the mouse again right after Esc, is no reason to stop. An error inside the program is.
addEventListener('unhandledrejection', e => { if (e.reason instanceof DOMException) { console.warn(String(e.reason)); e.preventDefault(); e.stopImmediatePropagation() } })
const broke = text => { if (/RuntimeError|abort|memory|wasm|\.framework\.js/i.test(text)) failed('Something in the stove broke. Your valley was saved a moment ago.'); return true }

// Unity 7000.0.0b1 fails on every touch in browsers that can suspend WebAssembly: its touch handler enters the game loop without
// being allowed to wait there. Only WebGPU needs that ability, so Unity is told that this browser does not have it.
if (window.WebAssembly) WebAssembly.promising = WebAssembly.Suspending = undefined

// Unity does not notice when a browser refuses the pointer or still waits for a click: it goes on as if it had it. So the page says how it is.
const held = () => { if (game) game.SendMessage('Hot Mitts', 'Held', !canvas.requestPointerLock || document.pointerLockElement ? 1 : 0) }
document.addEventListener('pointerlockchange', held)
document.addEventListener('pointerlockerror', () => { if (game) game.SendMessage('Hot Mitts', 'Refused') })

// Web hosts pack the program while they send it, but not the pictures and sounds. Those lie on the host packed, and are unpacked here as they arrive.
const get = window.fetch
window.fetch = async (url, how) => {
  if (!build.size || !String(url).endsWith(build.config.dataUrl)) return get(url, how)
  const r = await get(url + '.pack', how)
  if (!r.ok || !r.body) return r
  const head = new Headers(r.headers); head.delete('Content-Encoding'); head.set('Content-Length', build.size)
  return new Response(r.body.pipeThrough(new DecompressionStream('gzip')), { headers: head })
}

async function start() {
  if (location.protocol === 'file:') return failed('Browsers do not run this from a file. Put the folder on a web server, for example with: python3 -m http.server')
  if (!window.WebAssembly || !window.WebGL2RenderingContext || !window.DecompressionStream) return failed('This game needs a newer browser.')
  sew()
  await new Promise((yes, no) => { const s = document.createElement('script'); s.src = build.loader; s.onload = yes; s.onerror = () => no('The game could not be loaded. Check the connection and try again.'); document.body.append(s) })
  const gl = canvas.getContext('webgl2', { alpha: false, antialias: false, depth: true, stencil: true, powerPreference: 'high-performance' })
  if (!gl) return failed('This game needs WebGL 2. It may be switched off in this browser.')
  game = await createUnityInstance(canvas, { ...build.config, productVersion: build.loader /* so that the data of older versions is thrown away */, errorHandler: broke, autoSyncPersistentDataPath: true, devicePixelRatio: sharp(), fullscreenElementID: 'game', showBanner: (text, kind) => { if (kind === 'error') failed(text); else console.info(text) } }, p => { goal = Math.max(goal, p) })
  window.game = game
  insets(); rest(); held(); goal = 1; canvas.focus({ preventScroll: true })
  // asks the browser not to throw the saved game away when it tidies up; only Firefox would bother the player with the question
  if (navigator.storage && navigator.storage.persist && !/Firefox/.test(navigator.userAgent)) navigator.storage.persist()
  setTimeout(() => { over = true; boot.classList.add('gone'); setTimeout(() => { boot.hidden = true }, 550) }, 350)
}

$('retry').addEventListener('click', () => location.reload())
canvas.addEventListener('contextmenu', e => e.preventDefault())
// Tab opens the quilt instead of leaving the game
addEventListener('keydown', e => { if (e.key === 'Tab' && document.activeElement === canvas) e.preventDefault() })
addEventListener('resize', () => { insets(); setTimeout(insets, 350) })
addEventListener('orientationchange', () => setTimeout(insets, 350))
document.addEventListener('visibilitychange', () => { if (document.hidden) save() })
addEventListener('pagehide', save)
start().catch(failed)
