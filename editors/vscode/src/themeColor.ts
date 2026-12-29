/** A color with components from 0 to 255. */
type Color = [red: number, green: number, blue: number, alpha: number];

const functionPattern = /^(rgba?|hsla?|oklch)\((.*)\).*$/is;
const numberPattern = /^[+-]?(?:\d+\.?\d*|\.\d+)(?:e[+-]?\d+)?$/i;

/**
 * Reads a color as the library does in TailwindCssColorParser.cs, and returns it as #rrggbb or #rrggbbaa. Undefined when
 * it is not a color.
 */
export function parseColor(value: string, names: ReadonlyMap<string, string>): string | undefined {
  if (value.startsWith('#')) {
    const hex = value.slice(1).toLowerCase();
    const full = hex.length <= 4 ? [...hex].map((digit) => digit + digit).join('') : hex;
    return /^(?:[\da-f]{6}|[\da-f]{8})$/.test(full) ? toHex([0, 2, 4, 6].map((start) => parseInt(full.slice(start, start + 2) || 'ff', 16)) as Color) : undefined;
  }

  const [, name, content] = functionPattern.exec(value) ?? [];

  if (name === undefined) {
    return names.get(value.toLowerCase());
  }

  const color = parseFunction(name.toLowerCase(), content);
  return color === undefined || color.includes(NaN) ? undefined : toHex(color);
}

function parseFunction(name: string, content: string): Color | undefined {
  const slash = content.indexOf('/');
  const text = slash < 0 ? content : content.slice(0, slash);
  const parts = text.split(text.includes(',') ? ',' : /\s+/).map((part) => part.trim()).filter((part) => part !== '');
  let alpha = slash < 0 ? 1 : toNumber(content.slice(slash + 1).trim());

  // The alpha of rgba(1, 2, 3, 0.5).
  if (parts.length === 4 && slash < 0 && name !== 'oklch') {
    alpha = toNumber(parts.pop()!);
  }

  if (parts.length !== 3) {
    return undefined;
  }

  const [first, second, third] = parts;

  if (name.startsWith('rgb')) {
    const [red, green, blue] = parts.map((part) => (part.endsWith('%') ? toNumber(part) : toNumber(part) / 255));
    return toBytes(red, green, blue, alpha);
  }

  if (name.startsWith('hsl')) {
    const isPercent = second.endsWith('%') && third.endsWith('%');
    return isPercent ? fromHsl(toHue(first), toNumber(second), toNumber(third), alpha) : undefined;
  }

  return fromOklch(toNumber(first), toNumber(second, 0.4), toHue(third), alpha);
}

/** NaN when the text is not a finite number. */
function toNumber(text: string, percentScale = 1): number {
  const isPercent = text.endsWith('%');
  const number = isPercent ? text.slice(0, -1) : text;
  const value = numberPattern.test(number) ? Number(number) : NaN;
  return !Number.isFinite(value) ? NaN : isPercent ? (value / 100) * percentScale : value;
}

function toHue(text: string): number {
  const number = text.replace(/deg$/i, '');
  const hue = numberPattern.test(number) ? Number(number) % 360 : NaN;
  return hue < 0 ? hue + 360 : hue;
}

function fromHsl(hue: number, saturation: number, lightness: number, alpha: number): Color {
  const chroma = (1 - Math.abs(2 * lightness - 1)) * saturation;
  const x = chroma * (1 - Math.abs(((hue / 60) % 2) - 1));
  const base = lightness - chroma / 2;
  const sectors = [[chroma, x, 0], [x, chroma, 0], [0, chroma, x], [0, x, chroma], [x, 0, chroma], [chroma, 0, x]];
  const [red, green, blue] = sectors[Math.floor(hue / 60)] ?? [NaN, NaN, NaN];
  return toBytes(red + base, green + base, blue + base, alpha);
}

function fromOklch(lightness: number, chroma: number, hue: number, alpha: number): Color {
  const a = chroma * Math.cos((hue * Math.PI) / 180);
  const b = chroma * Math.sin((hue * Math.PI) / 180);

  // Bjorn Ottosson's conversion, with the same numbers as in the library.
  const l = (lightness + 0.3963377774 * a + 0.2158037573 * b) ** 3;
  const m = (lightness - 0.1055613458 * a - 0.0638541728 * b) ** 3;
  const s = (lightness - 0.0894841775 * a - 1.291485548 * b) ** 3;

  return toBytes(
    toSrgb(4.0767416621 * l - 3.3077115913 * m + 0.2309699292 * s),
    toSrgb(-1.2684380046 * l + 2.6097574011 * m - 0.3413193965 * s),
    toSrgb(-0.0041960863 * l - 0.7034186147 * m + 1.707614701 * s),
    alpha,
  );
}

function toSrgb(linear: number): number {
  return linear <= 0.0031308 ? 12.92 * linear : 1.055 * linear ** (1 / 2.4) - 0.055;
}

function toBytes(...components: Color): Color {
  return components.map((component) => Math.round(Math.min(Math.max(component, 0), 1) * 255)) as Color;
}

function toHex(color: Color): string {
  const digits = color.map((component) => component.toString(16).padStart(2, '0'));
  return `#${digits.slice(0, color[3] === 255 ? 3 : 4).join('')}`;
}
