// Makes the class names to compare: every name of Tailwind's own list, and each prefix of Tailwind with values that it may
// or may not take. The names follow from Tailwind, so a new version brings its new prefixes along.

// Values from Tailwind's scales, next to ones that are only close to them.
const values = [
  '', ...'0 1 2 3 4 5 7 12 13 50 75 90 95 99 100 101 150 250 500 999 1000 1500'.split(' '),
  ...'0.5 1.5 2.5 0.25 1.3 3.75 1/2 2/3 5/7 3/2 7/5 12/12 0/2 1.5/2 5% 33% 12.5% 33.3% 150%'.split(' '),
  ...'px full auto none fit min max screen lh dvw svh prose initial normal reverse first last x-reverse y-reverse'.split(' '),
  ...'3xs 2xs xs sm md lg xl 2xl 3xl 4xl 5xl 7xl 9xl tight start end center baseline stretch top left right bottom'.split(' '),
  ...'red-500 red-500/50 red-500/37 red-500/2.5 red-500/2.3 red-500/[0.3] red-500/[30%] red-55 red black white/20'.split(' '),
  ...'transparent current current/50 inherit inherit/50 sm/6 sm/2.5 sm/none sm/tight sm/[20px] sm/50 lg/37'.split(' '),
];

// For the prefixes that are whole classes, such as flex.
const fewValues = ['', '0', '1', '2', '1.5', 'sm', 'red-500', 'none', 'auto'];

// Forms of numbers. Tailwind takes few of them without brackets. The last one is a 3 in Arabic digits.
const numbers = '0 00 02 050 0.5 1.5 2.25 33.3 1.0 1.50 .5 5. +5 -5 1e2 1E1 5% 1.5% 150 1,000 ٣'.split(' ');
const fractions = '01/2 1/02 0/2 1.5/2 +1/2 1/-2 -1/2'.split(' ');
const stopPercentages = ['[33.3%]', '[-20%]', '[+5%]'];

const arbitraryValues = [
  ...'0 1 3 1.5 0.3 -2 300 10px -10px 1.5px 2rem 1.2em 0.5in 2cm 3mm 4pt 1pc 5Q 2ch 2ex 1lh 2cap 2ic 1rlh'.split(' '),
  ...'10vw 10vh 10vmin 10vmax 10dvh 10vi 50% 33.3% -20% 150% 45deg -45deg 0.5turn 100grad 1rad 200ms 0.2s'.split(' '),
  ...'red #f00 #ff000080 rgb(255_0_0) rgb(255_0_0_/_50%) rgba(255,0,0,0.5) hsl(200_50%_50%) oklch(0.7_0.1_200)'.split(' '),
  ...'color-mix(in_oklab,red,blue) transparent currentcolor inherit initial auto none normal bold 1fr'.split(' '),
  ...'10cqw 10cqmin calc(10vw+1px) calc(1px+2px) calc(100%-10px) min(10px,20px) max(10px,50%) clamp(1px,2px,3px)'.split(' '),
  ...'calc(1px-5px) calc(1in-1cm) calc(1em+2px) calc(1px_+_2px) calc(1+1) calc(1.5*1) calc(1-5) calc(0) calc(10%*2)'.split(' '),
  ...'calc(5%-10%) calc(45deg*2) calc(1s/4) calc(1s-2s) calc(1px+2) calc(1px*2px) calc(1px/0) calc(1px calc() --spacing(4)'.split(' '),
  ...'10px_20px 50%_20px 1px_2px_3px_4px auto_100px 10%_auto right_10px_bottom_20px center left_top cover circle to_right'.split(' '),
  ...'url(a.png) ease-in cubic-bezier(0,0,1,1) steps(4,end) 1/2 3/4 span_2 min-content max-content fit-content'.split(' '),
  ...'length:10px color:red number:3 percentage:50% inset_0_1px_2px_red 0_1px_2px_red smcp spin_1s_linear_infinite'.split(' '),
  ...`"smcp" 'smcp' "smcp","kern"_0 "smcp"_1 "smcp"_on "kern"_off "frac" smcp,kern=0 kern=0 "wght"_500`.split(' '),
];

const colorPrefixes = ['bg', 'text', 'border', 'ring', 'fill', 'shadow', 'from'];
const opacities = '50 2.5 0.5 37 100 101 [50%] [0.5] [.5] [50] 50%'.split(' ');

const variants = [
  ...'hover focus focus-within focus-visible active visited target checked indeterminate default optional required valid'.split(' '),
  ...'invalid user-valid in-range out-of-range placeholder-shown autofill read-only disabled enabled inert open empty'.split(' '),
  ...'first last only odd even first-of-type last-of-type only-of-type dark rtl ltr md print starting noscript'.split(' '),
  ...'contrast-more motion-safe motion-reduce portrait landscape pointer-coarse any-pointer-fine forced-colors'.split(' '),
  ...'data-active data-[size=large] aria-checked aria-expanded aria-busy aria-[sort=ascending] nth-3 nth-[2n+1]'.split(' '),
  ...'nth-last-2 nth-of-type-2 nth-last-of-type-2 [.active] [:pointerover] [&.x]'.split(' '),
];
const variantPrefixes = ['not', 'group', 'peer', 'in', 'has'];
const otherVariants = [
  ...'* ** before after first-letter first-line marker selection file placeholder backdrop details-content'.split(' '),
  ...'min-md max-md not-max-md not-min-md min-3xl min-[600px] max-[600px] min-[40rem] max-[30em] min-[50vw]'.split(' '),
  ...'min-[calc(40rem+1px)] max-[20cm] @min-[calc(10rem+1px)]'.split(' '),
  ...'@md @max-md @min-md @[475px] @min-[475px] @max-[475px] @md/x @max-md/x @sm/x_y not-@md'.split(' '),
  ...'data-foo-bar data-1 nth-0 nth-1.5 nth-odd nth-[odd] nth-[even] nth-[3] nth-[-n+3] aria-foo -hover'.split(' '),
  ...'supports-[display:grid] supports-grid not-supports-grid [&_p] [&>*] [&:hover] [&:nth-child(3)] [p] [&]'.split(' '),
  ...'[@media(width>=600px)] [@supports(display:grid)] hover/x md/x dark/x group/x has-checked/x not-hover/x in-hover/x'.split(' '),
];

const unique = (names) => [...new Set(names)].filter((name) => !/\s/.test(name));

/** The names without brackets, also with a minus sign. */
export function makePlainNames(designSystem, listed) {
  const statics = [...designSystem.utilities.keys('static')];
  const functional = [...designSystem.utilities.keys('functional')];
  const names = [...listed];

  for (const [prefixes, tried] of [[functional, values], [statics, fewValues]]) {
    for (const prefix of prefixes) {
      for (const value of tried) {
        const name = value === '' ? prefix : `${prefix}-${value}`;
        names.push(name, ...(name.startsWith('-') ? [] : [`-${name}`]));
      }
    }
  }

  return unique(names);
}

/** Every form of number for each class that ends in one. */
export function makeNumberNames(plainNames) {
  const beginnings = new Map();

  for (const name of plainNames) {
    const [, beginning, , ending] = name.includes('[') ? [] : (/^(.*?[-/])(\d+(?:\.\d+)?)(%?|\/\d+)$/.exec(name) ?? []);

    if (beginning !== undefined && !beginnings.has(`${beginning}|${ending.replace(/\d+/, 'n')}`)) {
      beginnings.set(`${beginning}|${ending.replace(/\d+/, 'n')}`, [beginning, ending]);
    }
  }

  const names = [];

  for (const [beginning, ending] of beginnings.values()) {
    names.push(...numbers.flatMap((number) => [ending, '', '%'].map((end) => beginning + number + end)));
    names.push(...fractions.map((fraction) => beginning + fraction));

    if (/(?:from|via|to)-/.test(beginning)) {
      names.push(...stopPercentages.map((value) => beginning.replace(/(from|via|to)-.*/, `$1-${value}`)));
    }
  }

  return unique(names);
}

/** Values in brackets, and the opacities of colors. */
export function makeArbitraryNames(designSystem) {
  return unique([
    ...[...designSystem.utilities.keys('functional')].flatMap((prefix) => arbitraryValues.map((value) => `${prefix}-[${value}]`)),
    ...colorPrefixes.flatMap((prefix) =>
      ['red-500', '[red]', '[#f00]'].flatMap((color) => opacities.map((opacity) => `${prefix}-${color}/${opacity}`))),
  ]);
}

/** Variants, each with a class that works everywhere. */
export function makeVariantNames() {
  return unique([
    ...variants,
    ...variants.flatMap((variant) => variantPrefixes.map((prefix) => `${prefix}-${variant}`)),
    ...variants.flatMap((variant) => [`group-${variant}/x`, `peer-${variant}/x`]),
    ...otherVariants,
  ].map((variant) => `${variant}:opacity-50`));
}
