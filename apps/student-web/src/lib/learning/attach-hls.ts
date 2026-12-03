/** Gắn playlist HLS vào thẻ `video`; trả hàm hủy. `onFatalError` gọi khi không phát tiếp được (vd Token phát hết hạn). */
export async function attachHls(
  video: HTMLVideoElement,
  playlistUrl: string,
  onFatalError: () => void,
): Promise<() => void> {
  // Safari phát HLS gốc; trình duyệt khác cần hls.js.
  if (video.canPlayType('application/vnd.apple.mpegurl') !== '') {
    video.src = playlistUrl;
    const handleError = () => {
      onFatalError();
    };
    video.addEventListener('error', handleError);
    return () => {
      video.removeEventListener('error', handleError);
      video.removeAttribute('src');
      video.load();
    };
  }
  const { default: Hls } = await import('hls.js');
  if (!Hls.isSupported()) {
    onFatalError();
    return () => {
      // Không có gì để hủy.
    };
  }
  const hls = new Hls();
  hls.on(Hls.Events.ERROR, (_event, data) => {
    if (data.fatal) {
      onFatalError();
    }
  });
  hls.loadSource(playlistUrl);
  hls.attachMedia(video);
  return () => {
    hls.destroy();
  };
}
