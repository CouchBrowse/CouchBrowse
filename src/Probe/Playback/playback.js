'use strict';
const clip = document.getElementById('clip');
const frames = document.getElementById('frames');

window.couchBrowse = {
  toggle() {
    if (!clip.paused) {
      clip.pause();
      return 'Paused';
    }
    clip.play().catch(() => {});
    return 'Play requested. Check position to verify playback.';
  },
  sample() {
    return clip.currentTime;
  },
  frames() {
    frames.hidden = !frames.hidden;
    return frames.hidden ? 'Main video' : 'Same-origin and cross-origin players';
  },
  popups() {
    for (let i = 0; i < 3; i++) window.open('popup.html', '_blank', 'noopener');
  }
};
