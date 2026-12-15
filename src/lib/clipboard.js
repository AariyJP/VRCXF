import { getFocusedWindow } from './activeWindowTracker';
import { readFileAsBase64 } from '../shared/utils/imageUpload';

function requireClipboard(targetWindow = getFocusedWindow()) {
    const clipboard = targetWindow?.navigator?.clipboard;
    if (!clipboard) {
        throw new Error('Clipboard API is unavailable');
    }
    return clipboard;
}

async function writeClipboard(write, writeNative) {
    const targetWindow = getFocusedWindow();
    if (writeNative && targetWindow !== window) {
        return writeNative();
    }
    try {
        return await write(targetWindow);
    } catch (error) {
        if (!writeNative) throw error;
        return writeNative();
    }
}

export async function writeClipboardText(text) {
    const writeNative =
        typeof WINDOWS !== 'undefined' && WINDOWS && typeof globalThis.AppApi?.SetClipboardText === 'function'
            ? () => AppApi.SetClipboardText(String(text))
            : window.electron?.setClipboardText
              ? () => window.electron.setClipboardText(String(text))
              : undefined;
    return writeClipboard((targetWindow) => requireClipboard(targetWindow).writeText(text), writeNative);
}

export async function readClipboardText() {
    return requireClipboard().readText();
}

export async function writeClipboardImage(blob, type = 'image/png') {
    const writeNative =
        typeof WINDOWS !== 'undefined' && WINDOWS && typeof globalThis.AppApi?.SetClipboardImage === 'function'
            ? async () => AppApi.SetClipboardImage(await readFileAsBase64(blob))
            : window.electron?.setClipboardImage
              ? async () => window.electron.setClipboardImage(await readFileAsBase64(blob))
              : undefined;
    return writeClipboard((targetWindow) => {
        const ClipboardItemCtor = targetWindow?.ClipboardItem ?? globalThis.ClipboardItem;
        return requireClipboard(targetWindow).write([new ClipboardItemCtor({ [type]: blob })]);
    }, writeNative);
}
