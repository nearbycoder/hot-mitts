// What the game asks of the web page around it, see Browser.cs
mergeInto(LibraryManager.library, {
  WebThumbs: function () { return matchMedia('(pointer: coarse)').matches ? 1 : 0; },
  WebGrows: function () { return document.fullscreenEnabled || document.webkitFullscreenEnabled ? 1 : 0; },

  // Minutes that the clock here is behind the one in Greenwich: .NET in a browser does not know where it is.
  WebBehind: function () { return new Date().getTimezoneOffset(); },

  // Saved games. Unity's own storage is written a moment later, and a tab that is being closed does not live that long.
  WebGet__deps: ['$UTF8ToString', '$stringToNewUTF8'],
  WebGet: function (name) { try { var text = localStorage.getItem('hot-mitts.' + UTF8ToString(name)); return text ? stringToNewUTF8(text) : 0; } catch (e) { return 0; } },
  WebPut__deps: ['$UTF8ToString'],
  WebPut: function (name, text) { var key = 'hot-mitts.' + UTF8ToString(name); try { localStorage.setItem(key, UTF8ToString(text)); return 1; } catch (e) { try { localStorage.removeItem(key); } catch (e) { } return 0; } },
  WebDrop__deps: ['$UTF8ToString'],
  WebDrop: function (name) { try { localStorage.removeItem('hot-mitts.' + UTF8ToString(name)); } catch (e) { } }
});
