'use strict';
// Counts mouse presses, mouse movement and scroll distance on this page only. Nothing is sent or stored.
const counter = document.querySelector('#page-clicks');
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
  if (counter) counter.textContent = clicks.toLocaleString('nb-NO');
});

let movement = 0;
let last = null;
document.addEventListener('mousemove', event => {
  if (fromTouch(event)) return;
  if (last) movement += Math.hypot(event.clientX - last.x, event.clientY - last.y);
  last = {x: event.clientX, y: event.clientY};
  if (moved) moved.textContent = formatDistance(movement);
});
// Start a new stretch when the pointer comes back, so the jump outside the window is not counted.
document.addEventListener('mouseleave', () => { last = null; });

let scrolling = 0;
let lastY = window.scrollY;
window.addEventListener('scroll', () => {
  scrolling += Math.abs(window.scrollY - lastY);
  lastY = window.scrollY;
  if (scrolled) scrolled.textContent = formatDistance(scrolling);
}, {passive: true});

// The top app bar takes a darker surface once the page is scrolled, as in Material Design 3.
const bar = document.querySelector('header');
if (bar) {
  const mark = () => bar.classList.toggle('scrolled', window.scrollY > 8);
  window.addEventListener('scroll', mark, {passive: true});
  mark();
}
