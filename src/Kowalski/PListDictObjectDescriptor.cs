using Claunia.PropertyList;
using Kowalski.Helpers;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Text;

namespace Kowalski
{
    public class PListDictObjectDescriptor : ICustomTypeDescriptor
    {
        private NSDictionary _dict;

        public PListDictObjectDescriptor(NSDictionary dict)
        {
            _dict = dict;
        }

        public AttributeCollection GetAttributes() => AttributeCollection.Empty;
        public string? GetClassName() => null;
        public string? GetComponentName() => null;
        public TypeConverter? GetConverter() => null;
        public EventDescriptor? GetDefaultEvent() => null;
        public PropertyDescriptor? GetDefaultProperty() => null;
        public object? GetEditor(Type editorBaseType) => null;
        public EventDescriptorCollection GetEvents() => EventDescriptorCollection.Empty;
        public EventDescriptorCollection GetEvents(Attribute[]? attributes) => EventDescriptorCollection.Empty;

        public PropertyDescriptorCollection GetProperties() => new PropertyDescriptorCollection(
            _dict.Where(x => x.Value is not (NSArray or NSDictionary or NSSet)).Select(x => new PListObjectPropertyDescriptor(x.Key,
                Array.Empty<Attribute>())
            {
                Object = x.Value,
                ObjectName = x.Key,
                Dict = _dict
            }).ToArray());

        public PropertyDescriptorCollection GetProperties(Attribute[]? attributes) => GetProperties();

        public object? GetPropertyOwner(PropertyDescriptor? pd) => this;
    }

    public class PListObjectPropertyDescriptor : PropertyDescriptor
    {
        public NSObject Object   { get; set; } = null!;
        public string ObjectName { get; set; } = string.Empty;

        public NSDictionary Dict { get; set; } = null!;

        public PListObjectPropertyDescriptor(MemberDescriptor descr) : base(descr)
        {
        }

        public PListObjectPropertyDescriptor(MemberDescriptor descr, Attribute[]? attrs) : base(descr, attrs)
        {
        }

        public PListObjectPropertyDescriptor(string name, Attribute[]? attrs) : base(name, attrs)
        {
        }

        public override Type ComponentType => typeof(PListDictObjectDescriptor);

        public override bool IsReadOnly => Object == null;

        public override Type PropertyType => Object?.ToObject().GetType() ?? typeof(string);

        public override bool CanResetValue(object component)
            => false;

        public override object? GetValue(object? component) => Object?.ToObject();

        public override void ResetValue(object component)
        { }

        public override void SetValue(object? component, object? value)
        {
            Object = NSObject.Wrap(value);
            Dict[ObjectName] = Object;
        }

        public override bool ShouldSerializeValue(object component) => true;

        public override object? GetEditor(Type editorBaseType)
        {
            if (Object is NSData && typeof(ByteArrayEditor).IsAssignableTo(editorBaseType))
                return new ByteArrayEditor();

            return base.GetEditor(editorBaseType);
        }
    }
}
