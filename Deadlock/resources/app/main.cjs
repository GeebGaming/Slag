'use strict';
const { app, BrowserWindow, dialog, Menu, session } = require('electron');
const path = require('node:path');

let window;
if (process.platform === 'win32') app.setAppUserModelId('Deadlock.Game');
if (process.platform === 'win32' && !app.requestSingleInstanceLock()) {
  app.quit();
} else {
  app.on('second-instance', () => {
    if (!window) return;
    if (window.isMinimized()) window.restore();
    window.focus();
  });
  app.on('window-all-closed', () => app.quit());
  app.whenReady().then(async () => {
    Menu.setApplicationMenu(null);
    const offline = session.defaultSession;
    offline.webRequest.onBeforeRequest(
      { urls: ['http://*/*', 'https://*/*', 'ws://*/*', 'wss://*/*'] },
      (_request, finish) => finish({ cancel: true })
    );
    const allowed = new Set(['fullscreen', 'pointerLock']);
    offline.setPermissionRequestHandler((_contents, permission, finish) => finish(allowed.has(permission)));
    offline.setPermissionCheckHandler((_contents, permission) => allowed.has(permission));
    offline.on('will-download', event => event.preventDefault());
    window = new BrowserWindow({
      title: 'Deadlock',
      backgroundColor: '#0b121e',
      width: 1320, height: 790, minWidth: 720, minHeight: 430,
      useContentSize: true, show: false, autoHideMenuBar: true,
      icon: process.platform === 'win32' ? path.join(__dirname, 'deadlock.ico') : undefined,
      webPreferences: {
        nodeIntegration: false,
        sandbox: true,
        contextIsolation: true,
        webSecurity: true,
        webviewTag: false,
        devTools: false
      }
    });
    window.once('closed', () => { window = null; });
    const contents = window.webContents;
    contents.setWindowOpenHandler(() => ({ action: 'deny' }));
    contents.on('will-navigate', event => event.preventDefault());
    contents.on('before-input-event', (event, input) => {
      if (input.key === 'F11' && input.type === 'keyDown' && !input.isAutoRepeat) {
        event.preventDefault();
        window.setFullScreen(!window.isFullScreen());
      }
    });
    window.maximize();
    window.show();
    await window.loadFile(path.join(__dirname, 'index.html'));
  }).catch(error => {
    dialog.showErrorBox('Deadlock could not open', 'Extract the complete game folder before launching.\n\n' + error.message);
    app.quit();
  });
}
