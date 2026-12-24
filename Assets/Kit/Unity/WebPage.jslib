mergeInto(LibraryManager.library, {
  KitReducedMotion: function () {
    return window.matchMedia('(prefers-reduced-motion: reduce)').matches ? 1 : 0
  },
  // Unity's Input.touchSupported is true in a web build even on a computer with no touch screen.
  KitFingerFirst: function () {
    return window.matchMedia('(pointer: coarse)').matches ? 1 : 0
  },
  KitHoldsMouse: function () {
    return document.pointerLockElement ? 1 : 0
  },
  // Unity drops the promise that the browser gives for the mouse, and its loader shows every dropped refusal as an
  // error box.
  KitLetMouseBeRefused: function () {
    var canvas = Module.canvas
    var ask = canvas.requestPointerLock
    canvas.requestPointerLock = function () {
      var asked = ask.apply(canvas, arguments)
      if (asked && asked.catch) asked.catch(function () {})
      return asked
    }
  },
  KitShareState: function (json) {
    window.gameState = UTF8ToString(json)
  },
  // The template gives Unity at most two screen pixels for each pixel of the page, so the canvas is asked and not the window.
  KitPixelRatio: function () {
    var canvas = Module.canvas
    return canvas.clientWidth ? canvas.width / canvas.clientWidth : 1
  },
  // A hidden tab stops the game loop but not the sound, so the music would play on.
  // The loop is not running to see that the page was hidden, so the page remembers it for the next frame.
  KitSleepWhenHidden: function () {
    document.addEventListener('visibilitychange', function () {
      if (document.hidden) Module.kitWasLeft = true
      var audio = typeof WEBAudio === 'undefined' ? null : WEBAudio.audioContext
      if (!audio) return
      if (document.hidden) audio.suspend()
      else audio.resume()
    })
  },
  KitWasLeft: function () {
    var left = Module.kitWasLeft
    Module.kitWasLeft = false
    return left ? 1 : 0
  },
})
