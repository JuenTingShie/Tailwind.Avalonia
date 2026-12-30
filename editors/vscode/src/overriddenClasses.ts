import type { ClassList } from './classList.ts';
import { indexOutsideBrackets } from './classContext.ts';
import type { OrderData } from './classOrder.ts';
import { comparePlaces, findClassLists, parseClass, splitClasses, type ParsedClass } from './classSorter.ts';
import type { ThemeProblem, ThemeVariables } from './themeVariables.ts';
import { readVariableClass, type VariableData } from './variableClass.ts';

/** What the class list says about the names of classes. */
interface KnownNames {
  names: ReadonlySet<string>;
  /** Names that take any number, with a 0 in its place: p-0, w-0/0, from-0%. */
  numbers: ReadonlySet<string>;
}

const numberAtEnd = /(?<=-)\d+(?:\.\d+)?(?:(%)|(\/)\d+)?$/;

/** By list, because there are thousands of classes and this runs for each key. */
const knownNames = new WeakMap<ClassList, KnownNames>();

/**
 * Finds the classes of every tw:Tw.Class in an AXAML file that have no effect, because others with the same variants set all
 * of their properties: p-2 in "p-4 p-2". In "p-4 pt-2" both count. The Visual Studio extension has the same logic in
 * OverriddenClasses.cs; class-list/overridden-cases.json tests both.
 */
export function findOverriddenClasses(data: OrderData, theme: { variables: ThemeVariables; list: ClassList }, axaml: string): ThemeProblem[] {
  const known = readNames(theme.list);

  return findClassLists(axaml).flatMap(({ start: listStart, text }) => {
    const classes = splitClasses(text)
      .map(({ raw, start }) => ({ ...parseClass(data, theme.variables, raw), start: listStart + start }))
      .filter((item) => isKnown(known, theme.list.variables, item));

    // The class that wins for each property. Other variants can apply at other times or to other elements.
    const winners = new Map<string, ParsedClass>();
    const propertiesOf = ({ prefix, utility, pattern }: ParsedClass) =>
      (data.properties.get(utility) ?? data.properties.get(pattern!) ?? []).map((property) => prefix + property);

    for (const item of classes) {
      for (const property of propertiesOf(item)) {
        const winner = winners.get(property);

        if (winner === undefined || compareStrength(item, winner) > 0) {
          winners.set(property, item);
        }
      }
    }

    return classes.flatMap((item) => {
      const others = [...new Set(propertiesOf(item).map((property) => winners.get(property)!.name))];

      // A class that is written twice wins with one of the two, and sorting takes the other one away.
      if (others.length === 0 || others.includes(item.name)) {
        return [];
      }

      const names = others.map((name) => `'${name}'`).join(' and ');
      const message = `'${item.name}' has no effect, because ${names} ${others.length === 1 ? 'sets' : 'set'} the same.`;
      return [{ message, start: item.start, length: item.raw.length }];
    });
  });
}

function compareStrength(left: ParsedClass, right: ParsedClass): number {
  return Number(left.isImportant) - Number(right.isImportant) || comparePlaces(left, right);
}

/** Whether the class exists. The patterns also match names such as text-unknown. */
function isKnown({ names, numbers }: KnownNames, variables: VariableData, { utility, pattern }: ParsedClass): boolean {
  if (pattern === undefined) {
    return false;
  }

  const slash = indexOutsideBrackets(utility, '/');
  const plain = slash < 0 ? utility : utility.slice(0, slash);

  if (plain.endsWith(')')) {
    return readVariableClass(variables, plain) !== undefined;
  }

  return names.has(utility) || names.has(plain) || plain.endsWith(']') || numbers.has(toNumberName(utility));
}

function readNames(list: ClassList): KnownNames {
  let known = knownNames.get(list);

  if (known === undefined) {
    known = {
      names: new Set(list.classes.map(([name]) => name)),
      // The number in bg-red-500 is a part of the name.
      numbers: new Set(list.classes.filter(([name, , color]) => color === undefined && numberAtEnd.test(name)).map(([name]) => toNumberName(name))),
    };
    knownNames.set(list, known);
  }

  return known;
}

function toNumberName(name: string): string {
  return name.replace(numberAtEnd, (_, percent: string | undefined, slash: string | undefined) => `0${percent ?? ''}${slash === undefined ? '' : '/0'}`);
}
