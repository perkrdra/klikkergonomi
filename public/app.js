'use strict';
// Counts mouse presses, mouse movement and scroll distance on this page only. Nothing is sent or stored.
const counter = document.querySelector('#page-clicks');
const unit = document.querySelector('#page-clicks-unit');
const moved = document.querySelector('#page-move');
const scrolled = document.querySelector('#page-scroll');

// CSS defines 96 px per inch, so this gives the distance in centimetres.
const CM_PER_PX = 2.54 / 96;
const formatDistance = px => {
  const cm = px * CM_PER_PX;
  return cm < 100
    ? `${Math.round(cm).toLocaleString('nb-NO')} cm`
    : `${(cm / 100).toLocaleString('nb-NO', {minimumFractionDigits: 1, maximumFractionDigits: 1})} m`;
};
const fromTouch = event => event.sourceCapabilities?.firesTouchEvents;

let clicks = 0;
document.addEventListener('mousedown', event => {
  if (fromTouch(event)) return;
  clicks++;
  counter.textContent = clicks.toLocaleString('nb-NO');
  unit.textContent = clicks === 1 ? 'gang' : 'ganger';
});

let movement = 0;
let last = null;
document.addEventListener('mousemove', event => {
  if (fromTouch(event)) return;
  if (last) movement += Math.hypot(event.clientX - last.x, event.clientY - last.y);
  last = {x: event.clientX, y: event.clientY};
  moved.textContent = formatDistance(movement);
});
// Start a new stretch when the pointer comes back, so the jump outside the window is not counted.
document.addEventListener('mouseleave', () => { last = null; });

let scrolling = 0;
let lastY = window.scrollY;
window.addEventListener('scroll', () => {
  scrolling += Math.abs(window.scrollY - lastY);
  lastY = window.scrollY;
  scrolled.textContent = formatDistance(scrolling);
}, {passive: true});
