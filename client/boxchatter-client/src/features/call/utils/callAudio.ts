let audioCtx: AudioContext | null = null;
let ringTimer: number | null = null;
let ringbackTimer: number | null = null;
let didVibrate = false;

function safeVibrate(pattern: VibratePattern): void {
  if (typeof navigator === 'undefined' || typeof navigator.vibrate !== 'function') {
    return;
  }

  // Avoid Chrome [Intervention] console errors before the user interacts with the page.
  const hasActivation = (navigator as Navigator & { userActivation?: { hasBeenActive?: boolean } })
    .userActivation?.hasBeenActive;
  if (pattern === 0 ? !didVibrate : !hasActivation) {
    return;
  }

  try {
    navigator.vibrate(pattern);
    didVibrate = pattern !== 0;
  } catch {
    // Ignore vibrate restrictions.
  }
}

function ensureAudioContext(): AudioContext | null {
  if (typeof window === 'undefined') {
    return null;
  }

  const Ctor =
    window.AudioContext ||
    (window as unknown as { webkitAudioContext?: typeof AudioContext }).webkitAudioContext;
  if (!Ctor) {
    return null;
  }

  try {
    if (!audioCtx || audioCtx.state === 'closed') {
      audioCtx = new Ctor();
    }
    if (audioCtx.state === 'suspended') {
      void audioCtx.resume().catch(() => {
        // Autoplay policy may block before first user interaction.
      });
    }
    return audioCtx;
  } catch {
    return null;
  }
}

function playTone(frequency: number, durationMs: number, volume = 0.08, delayMs = 0): void {
  const ctx = ensureAudioContext();
  if (!ctx || ctx.state !== 'running') {
    return;
  }

  try {
    const startAt = ctx.currentTime + delayMs / 1000;
    const stopAt = startAt + durationMs / 1000;
    const osc = ctx.createOscillator();
    const gain = ctx.createGain();

    osc.type = 'sine';
    osc.frequency.setValueAtTime(frequency, startAt);

    gain.gain.setValueAtTime(0.0001, startAt);
    gain.gain.exponentialRampToValueAtTime(volume, startAt + 0.02);
    gain.gain.exponentialRampToValueAtTime(0.0001, stopAt);

    osc.connect(gain);
    gain.connect(ctx.destination);
    osc.start(startAt);
    osc.stop(stopAt + 0.02);
  } catch {
    // Ignore audio errors on restricted browsers.
  }
}

export function unlockCallAudio(): void {
  ensureAudioContext();
}

export function startIncomingRingtone(): void {
  stopCallAudio();

  const chime = () => {
    playTone(587.33, 220, 0.09, 0);
    playTone(880, 320, 0.09, 250);
    safeVibrate([220, 120, 220]);
  };

  chime();
  ringTimer = window.setInterval(chime, 2200);
}

export function startOutgoingRingback(): void {
  stopCallAudio();

  const pulse = () => {
    playTone(440, 480, 0.05, 0);
    playTone(480, 480, 0.04, 0);
  };

  pulse();
  ringbackTimer = window.setInterval(pulse, 2600);
}

export function playCallConnectedTone(): void {
  stopCallAudio();
  playTone(523.25, 110, 0.06, 0);
  playTone(659.25, 150, 0.06, 110);
}

export function playCallEndedTone(): void {
  stopCallAudio();
  playTone(440, 140, 0.05, 0);
  playTone(330, 220, 0.05, 140);
}

export function stopCallAudio(): void {
  if (ringTimer !== null) {
    window.clearInterval(ringTimer);
    ringTimer = null;
  }
  if (ringbackTimer !== null) {
    window.clearInterval(ringbackTimer);
    ringbackTimer = null;
  }
  safeVibrate(0);
}
