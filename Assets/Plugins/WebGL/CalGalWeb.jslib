// Calls from the game (C#) into the web page (index.html). Only used in WebGL builds.
mergeInto(LibraryManager.library, {
  // Show the page's fullscreen button only where it doesn't cover game UI
  // (main menu and active play), hide it over pause / settings / story / end screens.
  CG_SetFullscreenButtonAllowed: function (allowed) {
    window.cgFullscreenAllowed = !!allowed;
    if (typeof window.cgUpdateFullscreenButton === "function") window.cgUpdateFullscreenButton();
  }
});
