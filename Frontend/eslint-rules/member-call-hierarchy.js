const LEVELS = { private: 1, protected: 2, public: 3 };
function levelOf(member) {
  if (member.key && member.key.type === 'PrivateIdentifier') {
    return LEVELS.private;
  }
  return LEVELS[member.accessibility ?? 'public'];
}
function nameOf(key) {
  return key.type === 'Identifier' || key.type === 'PrivateIdentifier'
    ? key.name
    : undefined;
}
function declaredMembers(classBody) {
  const members = new Map();
  for (const member of classBody.body) {
    const name = member.key ? nameOf(member.key) : undefined;
    if (name !== undefined && member.kind !== 'constructor') {
      members.set(name, levelOf(member));
    }
    if (member.kind === 'constructor') {
      for (const parameter of member.value.params) {
        if (
          parameter.type === 'TSParameterProperty' &&
          parameter.parameter.type === 'Identifier'
        ) {
          members.set(
            parameter.parameter.name,
            LEVELS[parameter.accessibility ?? 'public'],
          );
        }
      }
    }
  }
  return members;
}
const memberCallHierarchy = {
  meta: {
    type: 'problem',
    docs: {
      description:
        'A method never calls a member of the same class with a higher visibility, and public or protected methods never call each other.',
    },
    messages: {
      higher:
        '{{caller}} ({{callerLevel}}) calls {{callee}}, which is more visible ({{calleeLevel}}).',
      wrapping:
        '{{caller}} ({{callerLevel}}) calls {{callee}} ({{calleeLevel}}): extract the shared logic into a private method.',
    },
    schema: [],
  },
  create(context) {
    const names = { 1: 'private', 2: 'protected', 3: 'public' };
    return {
      'CallExpression > MemberExpression.callee'(node) {
        if (node.object.type !== 'ThisExpression') {
          return;
        }
        const ancestors = context.sourceCode.getAncestors(node);
        const callerMember = [...ancestors]
          .reverse()
          .find(
            (ancestor) =>
              ancestor.type === 'MethodDefinition' ||
              ancestor.type === 'PropertyDefinition',
          );
        if (
          callerMember === undefined ||
          callerMember.parent.type !== 'ClassBody'
        ) {
          return;
        }
        const callee = nameOf(node.property);
        const calleeLevel =
          callee === undefined
            ? undefined
            : declaredMembers(callerMember.parent).get(callee);
        if (calleeLevel === undefined) {
          return;
        }
        const callerLevel =
          callerMember.kind === 'constructor'
            ? LEVELS.public
            : levelOf(callerMember);
        const data = {
          caller:
            callerMember.kind === 'constructor'
              ? 'constructor'
              : nameOf(callerMember.key),
          callerLevel: names[callerLevel],
          callee,
          calleeLevel: names[calleeLevel],
        };
        if (calleeLevel > callerLevel) {
          context.report({ node, messageId: 'higher', data });
        } else if (
          callerLevel >= LEVELS.protected &&
          calleeLevel >= LEVELS.protected
        ) {
          context.report({ node, messageId: 'wrapping', data });
        }
      },
    };
  },
};

module.exports = { rules: { 'member-call-hierarchy': memberCallHierarchy } };
