'use strict';
// Counts mouse button presses on this page only. Nothing is sent or stored.
const counter = document.querySelector('#page-clicks');
let clicks = 0;
document.addEventListener('mousedown', event => {
  if (event.sourceCapabilities?.firesTouchEvents) return;
  clicks++;
  counter.textContent = clicks.toLocaleString('nb-NO');
});
