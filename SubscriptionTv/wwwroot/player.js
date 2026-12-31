let api, player, host, wantedId;

const loadApi = () =>
  (api ??= new Promise((resolve) => {
    window.onYouTubeIframeAPIReady = resolve;
    document.head.append(Object.assign(document.createElement('script'), { src: 'https://www.youtube.com/iframe_api' }));
  }));

export function show(newHost, id, home) {
  wantedId = id;
  if (newHost === host) {
    player?.loadVideoById?.(id); // antes do onReady o método não existe; o onReady cuida do wantedId
    return;
  }
  host = newHost;
  player = undefined;
  loadApi().then(() => {
    if (host !== newHost) return;
    const width = Math.min(960, window.innerWidth - 32);
    // o YT.Player troca o elemento por um iframe, então ele recebe um filho e não o elemento do Blazor
    player = new YT.Player(newHost.appendChild(document.createElement('div')), {
      width,
      height: Math.round((width * 9) / 16),
      videoId: id,
      events: {
        onReady: (e) => (wantedId === id ? e.target.playVideo() : e.target.loadVideoById(wantedId)),
        onStateChange: (e) => e.data === YT.PlayerState.ENDED && home.invokeMethodAsync('Step', 1),
        onError: () => home.invokeMethodAsync('Step', 1),
      },
    });
  });
}
