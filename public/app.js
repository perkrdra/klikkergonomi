'use strict';
// Counts mouse button presses and scroll distance on this page only. Nothing is sent or stored.
const counter = document.querySelector('#page-clicks');
const scrolled = document.querySelector('#page-scroll');
let clicks = 0;
document.addEventListener('mousedown', event => {
  if (event.sourceCapabilities?.firesTouchEvents) return;
  clicks++;
  counter.textContent = clicks.toLocaleString('nb-NO');
});

// CSS defines 96 px per inch, so this gives the distance in centimetres.
const CM_PER_PX = 2.54 / 96;
let distance = 0;
let lastY = window.scrollY;
window.addEventListener('scroll', () => {
  const y = window.scrollY;
  distance += Math.abs(y - lastY);
  lastY = y;
  const cm = distance * CM_PER_PX;
  scrolled.textContent = cm < 100
    ? `${Math.round(cm).toLocaleString('nb-NO')} cm`
    : `${(cm / 100).toLocaleString('nb-NO', {minimumFractionDigits: 1, maximumFractionDigits: 1})} m`;
}, {passive: true});
