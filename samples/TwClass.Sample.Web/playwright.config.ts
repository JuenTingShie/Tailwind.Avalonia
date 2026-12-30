import { defineConfig } from '@playwright/test'

const port = 4322
// Draws WebGL without a graphics card, as on a build server.
const drawing = ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist']

export default defineConfig({
    testDir: 'tests',
    timeout: 120_000,
    // The 5 seconds of Playwright are too short for a build server that also runs another test.
    expect: { timeout: 30_000 },
    // Drawing without a graphics card keeps the processor busy, so more workers only make every test slower.
    workers: 2,
    fullyParallel: true,
    forbidOnly: !!process.env['CI'],
    reporter: 'list',
    use: { baseURL: `http://localhost:${port}`, channel: 'chrome', trace: 'retain-on-failure' },
    // --ignore-lock keeps the server in the foreground.
    webServer: { command: `astro preview --ignore-lock --port ${port}`, port, reuseExistingServer: !process.env['CI'] },
    // The phone comes first, because its tests take longer and would otherwise be left for the end.
    projects: [
        {
            // The scale is set for the whole browser: the one that Playwright emulates does not reach the canvas.
            name: 'phone',
            testMatch: ['**/phone.test.ts', '**/examples.test.ts'],
            use: {
                viewport: null,
                hasTouch: true,
                launchOptions: { args: [...drawing, '--force-device-scale-factor=3', '--window-size=390,844'] },
            },
        },
        {
            name: 'desktop',
            testIgnore: '**/phone.test.ts',
            use: { viewport: { width: 1280, height: 900 }, launchOptions: { args: drawing } },
        },
    ],
})
