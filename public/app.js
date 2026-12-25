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
  counter.textContent = clicks.toLocaleString('nb-NO');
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

// The rest is decoration: nothing below counts, stores or sends anything.
const calm = window.matchMedia?.('(prefers-reduced-motion: reduce)').matches;

// A small pointer follows the dotted trail down the page as you scroll.
const trail = document.querySelector('.trail path');
const pointer = document.querySelector('.trail-cursor');
if (trail && pointer) {
  const length = trail.getTotalLength();
  let queued = false;
  const place = () => {
    queued = false;
    const box = trail.ownerSVGElement.getBoundingClientRect();
    if (!box.height) return; // the trail is hidden on small screens
    const room = document.documentElement.scrollHeight - window.innerHeight;
    const progress = room > 0 ? Math.min(1, Math.max(0, window.scrollY / room)) : 0;
    // Aim a little above the middle of the window at the top and near the bottom at the end.
    const target = window.innerHeight * (0.42 + 0.45 * progress);
    const y = Math.min(1000, Math.max(0, (target - box.top) / box.height * 1000));
    // The trail only runs downwards, so a binary search finds the point at height y.
    let low = 0;
    let high = length;
    for (let i = 0; i < 18; i++) {
      const mid = (low + high) / 2;
      if (trail.getPointAtLength(mid).y < y) low = mid; else high = mid;
    }
    const point = trail.getPointAtLength(low);
    pointer.style.left = `${point.x}%`;
    pointer.style.top = `${point.y / 10}%`;
    pointer.classList.add('on');
  };
  const queue = () => { if (!queued) { queued = true; window.requestAnimationFrame(place); } };
  window.addEventListener('scroll', queue, {passive: true});
  window.addEventListener('resize', queue);
  queue();
  if (!calm) {
    document.addEventListener('mouseup', () => {
      pointer.classList.remove('ping');
      void pointer.offsetWidth; // restart the ripple
      pointer.classList.add('ping');
    });
  }
}

// Content below the first screen glides in when it is scrolled into view.
if (!calm && 'IntersectionObserver' in window) {
  const groups = ['.live', '.section > .eyebrow', '.section > h2', '.grid > article', '.note', '.split-body > *', '.big-words > span', '.sum',
    '.ethos-body > .eyebrow', '.ethos-body > h2', '.sources > div', '.ethos-end', '.roles > div', '.app-panel', '.week-card', '.closing-wrap > *'];
  const seen = new IntersectionObserver(entries => {
    for (const entry of entries) {
      if (!entry.isIntersecting) continue;
      entry.target.classList.remove('pre');
      seen.unobserve(entry.target);
    }
  }, {rootMargin: '0px 0px -8% 0px'});
  for (const element of document.querySelectorAll(groups.join(','))) {
    if (element.getBoundingClientRect().top < window.innerHeight * 0.92) continue; // already on screen
    const order = [...element.parentElement.children].indexOf(element);
    element.style.setProperty('--d', `${Math.min(order, 4) * 90}ms`);
    element.classList.add('rv', 'pre');
    seen.observe(element);
  }
}
